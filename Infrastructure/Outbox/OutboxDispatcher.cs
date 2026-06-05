using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Platform.BuildingBlocks.DateTimes;
using Platform.Contracts.Messages.Identity;
using Platform.Identity.API.Infrastructure.Configurations;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Identity.API.Infrastructure.Messaging;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.Messaging.Abstractions;

namespace Platform.Identity.API.Infrastructure.Outbox;

public sealed class OutboxDispatcher : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly OutboxProcessingOptions _processingOptions;
    private readonly ILogger<OutboxDispatcher> _logger;

    public OutboxDispatcher(
        IServiceScopeFactory serviceScopeFactory,
        IOptions<OutboxProcessingOptions> processingOptions,
        ILogger<OutboxDispatcher> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _processingOptions = processingOptions.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Identity outbox dispatch cycle failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(_processingOptions.DispatchIntervalSeconds.GetValueOrDefault()), stoppingToken);
        }
    }

    private async Task DispatchBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IKafkaMessagePublisher>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<IdentityUserSyncedOptions>>().Value;

        var messages = await dbContext.OutboxMessages
            .Where(x => x.ProcessedAt == null && (x.NextRetryAt == null || x.NextRetryAt <= Clock.Now))
            .OrderBy(x => x.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
            return;

        foreach (var message in messages)
        {
            try
            {
                await PublishAsync(publisher, options, message, cancellationToken);
                message.ProcessedAt = Clock.Now;
                message.NextRetryAt = null;
                message.Error = null;
            }
            catch (Exception ex)
            {
                message.RetryCount++;
                message.Error = ex.Message;

                if (message.RetryCount < options.MaxRetryCount.GetValueOrDefault())
                {
                    message.NextRetryAt = Clock.Now.Add(OutboxRetryDelayCalculator.Calculate(
                        message.RetryCount,
                        _processingOptions.BaseRetryDelaySeconds.GetValueOrDefault(),
                        _processingOptions.MaxRetryDelaySeconds.GetValueOrDefault()));
                    _logger.LogWarning(
                        ex,
                        "Identity outbox message {OutboxMessageId} failed to publish. RetryCount={RetryCount}. NextRetryAt={NextRetryAt}.",
                        message.Id,
                        message.RetryCount,
                        message.NextRetryAt);
                    continue;
                }

                try
                {
                    await PublishDeadLetterAsync(publisher, options, message, ex.Message, cancellationToken);
                    message.ProcessedAt = Clock.Now;
                    message.NextRetryAt = null;
                    message.Error = null;
                }
                catch (Exception deadLetterException)
                {
                    message.Error = deadLetterException.Message;
                    message.NextRetryAt = Clock.Now.Add(OutboxRetryDelayCalculator.Calculate(
                        message.RetryCount,
                        _processingOptions.BaseRetryDelaySeconds.GetValueOrDefault(),
                        _processingOptions.MaxRetryDelaySeconds.GetValueOrDefault()));
                    _logger.LogWarning(
                        deadLetterException,
                        "Identity outbox message {OutboxMessageId} failed to publish to dead-letter topic. NextRetryAt={NextRetryAt}.",
                        message.Id,
                        message.NextRetryAt);
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task PublishAsync(
        IKafkaMessagePublisher publisher,
        IdentityUserSyncedOptions options,
        OutboxMessageModel outboxMessage,
        CancellationToken cancellationToken)
    {
        switch (outboxMessage.MessageType)
        {
            case IdentityMessageTypes.IdentityUserSynced:
                var message = JsonSerializer.Deserialize<IdentityUserSynced>(outboxMessage.Payload, JsonOptions)
                    ?? throw new InvalidOperationException("IdentityUserSynced payload is invalid.");
                await publisher.PublishAsync(options.Topic, message.UserId.ToString(), message, cancellationToken);
                break;

            default:
                throw new InvalidOperationException($"Unsupported outbox message type '{outboxMessage.MessageType}'.");
        }
    }

    private static async Task PublishDeadLetterAsync(
        IKafkaMessagePublisher publisher,
        IdentityUserSyncedOptions options,
        OutboxMessageModel outboxMessage,
        string error,
        CancellationToken cancellationToken)
    {
        switch (outboxMessage.MessageType)
        {
            case IdentityMessageTypes.IdentityUserSynced:
                var message = JsonSerializer.Deserialize<IdentityUserSynced>(outboxMessage.Payload, JsonOptions)
                    ?? throw new InvalidOperationException("IdentityUserSynced payload is invalid.");

                await publisher.PublishAsync(
                    options.DeadLetterTopic,
                    message.UserId.ToString(),
                    new IdentityUserSyncedDeadLetterEnvelope
                    {
                        Payload = message,
                        MessageType = outboxMessage.MessageType,
                        RetryCount = outboxMessage.RetryCount,
                        LastError = error,
                        FailedAtUtc = Clock.Now,
                        OccurredAtUtc = message.OccurredAtUtc,
                        OutboxMessageId = outboxMessage.Id
                    },
                    cancellationToken);
                break;

            default:
                throw new InvalidOperationException($"Unsupported outbox message type '{outboxMessage.MessageType}'.");
        }
    }
}
