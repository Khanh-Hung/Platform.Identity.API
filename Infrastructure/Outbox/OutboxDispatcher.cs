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
using Platform.Messaging.Hosting;
using Platform.Messaging.Helpers;

namespace Platform.Identity.API.Infrastructure.Outbox;

public sealed class OutboxDispatcher : KafkaOutboxDispatcherBase<ClaimedOutboxMessage>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan DispatchLeaseDuration = TimeSpan.FromMinutes(5);
    private static readonly KafkaOutboxMessageTypeRegistry<OutboxPublishContext> PublishRegistry = CreatePublishRegistry();
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly OutboxProcessingOptions _processingOptions;
    private readonly IdentityUserSyncedOptions _identityUserSyncedOptions;
    private readonly ILogger<OutboxDispatcher> _logger;

    public OutboxDispatcher(
        IServiceScopeFactory serviceScopeFactory,
        IOptions<IdentityUserSyncedOptions> identityUserSyncedOptions,
        IOptions<OutboxProcessingOptions> processingOptions,
        ILogger<OutboxDispatcher> logger)
        : base(
            processingOptions.Value.DispatchIntervalSeconds.GetValueOrDefault(),
            identityUserSyncedOptions.Value.MaxRetryCount.GetValueOrDefault(),
            logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _identityUserSyncedOptions = identityUserSyncedOptions.Value;
        _processingOptions = processingOptions.Value;
        _logger = logger;
    }

    private Task DispatchBatchAsync(CancellationToken cancellationToken)
        => DispatchBatchAsyncCore(cancellationToken);

    protected override async Task<IReadOnlyCollection<ClaimedOutboxMessage>> ClaimDueMessagesAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        return await ClaimDueMessagesAsync(dbContext, batchSize: 20, cancellationToken);
    }

    protected override int GetRetryCount(ClaimedOutboxMessage message) => message.RetryCount;

    protected override void SetRetryCount(ClaimedOutboxMessage message, int retryCount) => message.RetryCount = retryCount;

    protected override async Task PublishAsync(ClaimedOutboxMessage message, CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IKafkaMessagePublisher>();
        await PublishRegistry.PublishAsync(
            message.MessageType,
            new OutboxPublishContext(publisher, _identityUserSyncedOptions, message),
            cancellationToken);
    }

    private static async Task<List<ClaimedOutboxMessage>> ClaimDueMessagesAsync(
        IdentityDbContext dbContext,
        int batchSize,
        CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsRelational())
        {
            var now = Clock.Now;
            var fallbackMessages = await dbContext.OutboxMessages
                .Where(x => x.ProcessedAt == null && (x.NextRetryAt == null || x.NextRetryAt <= now))
                .OrderBy(x => x.CreatedAt)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

            if (fallbackMessages.Count == 0)
                return [];

            var leaseUntil = now.Add(DispatchLeaseDuration);
            foreach (var message in fallbackMessages)
                message.NextRetryAt = leaseUntil;

            await dbContext.SaveChangesAsync(cancellationToken);

            return fallbackMessages
                .Select(message => new ClaimedOutboxMessage
                {
                    Id = message.Id,
                    MessageType = message.MessageType,
                    Payload = message.Payload,
                    ProcessedAt = message.ProcessedAt,
                    NextRetryAt = message.NextRetryAt,
                    Error = message.Error,
                    RetryCount = message.RetryCount,
                    CreatedAt = message.CreatedAt
                })
                .ToList();
        }

        var currentTime = Clock.Now;
        return await RelationalLeaseClaimHelper.ClaimBatchAsync(
            dbContext,
            """
            UPDATE "OutboxMessages" AS outbox
            SET "NextRetryAt" = @leaseUntil,
                "UpdatedAt" = @now,
                "UpdatedBy" = @updatedBy
            WHERE outbox."Id" IN (
                SELECT candidate."Id"
                FROM "OutboxMessages" AS candidate
                WHERE candidate."ProcessedAt" IS NULL
                  AND (candidate."NextRetryAt" IS NULL OR candidate."NextRetryAt" <= @now)
                ORDER BY candidate."CreatedAt"
                FOR UPDATE SKIP LOCKED
                LIMIT @batchSize
            )
            RETURNING outbox."Id", outbox."MessageType", outbox."Payload", outbox."ProcessedAt", outbox."NextRetryAt", outbox."Error", outbox."RetryCount", outbox."CreatedAt";
            """,
            command =>
            {
                DbCommandParameterHelper.AddParameter(command, "@leaseUntil", currentTime.Add(DispatchLeaseDuration));
                DbCommandParameterHelper.AddParameter(command, "@now", currentTime);
                DbCommandParameterHelper.AddParameter(command, "@updatedBy", "system");
                DbCommandParameterHelper.AddParameter(command, "@batchSize", batchSize);
            },
            reader => new ClaimedOutboxMessage
            {
                Id = reader.GetGuid(0),
                MessageType = reader.GetString(1),
                Payload = reader.GetString(2),
                ProcessedAt = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                NextRetryAt = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                Error = reader.IsDBNull(5) ? null : reader.GetString(5),
                RetryCount = reader.GetInt32(6),
                CreatedAt = reader.GetDateTime(7)
            },
            cancellationToken);
    }

    protected override async Task PublishDeadLetterAsync(ClaimedOutboxMessage message, string error, CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IKafkaMessagePublisher>();
        await PublishRegistry.PublishDeadLetterAsync(
            message.MessageType,
            new OutboxPublishContext(publisher, _identityUserSyncedOptions, message),
            error,
            cancellationToken);
    }

    protected override async Task MarkProcessedAsync(ClaimedOutboxMessage message, CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await MarkProcessedAsync(dbContext, message.Id, cancellationToken);
    }

    private static Task MarkProcessedAsync(
        IdentityDbContext dbContext,
        Guid outboxMessageId,
        CancellationToken cancellationToken)
        => EntityMutationHelper.UpdateAsync(
            dbContext,
            dbContext.OutboxMessages.Where(x => x.Id == outboxMessageId),
            setters => setters
                .SetProperty(x => x.ProcessedAt, Clock.Now)
                .SetProperty(x => x.NextRetryAt, (DateTime?)null)
                .SetProperty(x => x.Error, (string?)null),
            token => dbContext.OutboxMessages.FirstOrDefaultAsync(x => x.Id == outboxMessageId, token),
            message =>
            {
                message.ProcessedAt = Clock.Now;
                message.NextRetryAt = null;
                message.Error = null;
            },
            cancellationToken);

    protected override async Task<DateTime> ScheduleRetryAsync(
        ClaimedOutboxMessage message,
        int retryCount,
        string error,
        CancellationToken cancellationToken)
    {
        var nextRetryAt = Clock.Now.Add(RetryDelayCalculator.Calculate(
            retryCount,
            _processingOptions.BaseRetryDelaySeconds.GetValueOrDefault(),
            _processingOptions.MaxRetryDelaySeconds.GetValueOrDefault()));

        using var scope = _serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await ScheduleRetryAsync(dbContext, message.Id, retryCount, error, nextRetryAt, cancellationToken);
        return nextRetryAt;
    }

    protected override void OnRetryScheduled(ClaimedOutboxMessage message, int retryCount, DateTime nextRetryAt, Exception exception)
    {
        _logger.LogWarning(
            exception,
            "Identity outbox message {OutboxMessageId} failed to publish. RetryCount={RetryCount}. NextRetryAt={NextRetryAt}.",
            message.Id,
            retryCount,
            nextRetryAt);
    }

    protected override void OnDeadLetterPublishFailed(ClaimedOutboxMessage message, DateTime nextRetryAt, Exception exception)
    {
        _logger.LogWarning(
            exception,
            "Identity outbox message {OutboxMessageId} failed to publish to dead-letter topic. NextRetryAt={NextRetryAt}.",
            message.Id,
            nextRetryAt);
    }

    private static Task ScheduleRetryAsync(
        IdentityDbContext dbContext,
        Guid outboxMessageId,
        int retryCount,
        string error,
        DateTime nextRetryAt,
        CancellationToken cancellationToken)
        => EntityMutationHelper.UpdateAsync(
            dbContext,
            dbContext.OutboxMessages.Where(x => x.Id == outboxMessageId),
            setters => setters
                .SetProperty(x => x.RetryCount, retryCount)
                .SetProperty(x => x.Error, error)
                .SetProperty(x => x.NextRetryAt, nextRetryAt),
            token => dbContext.OutboxMessages.FirstOrDefaultAsync(x => x.Id == outboxMessageId, token),
            message =>
            {
                message.RetryCount = retryCount;
                message.Error = error;
                message.NextRetryAt = nextRetryAt;
            },
            cancellationToken);

    private static KafkaOutboxMessageTypeRegistry<OutboxPublishContext> CreatePublishRegistry()
    {
        return new KafkaOutboxMessageTypeRegistry<OutboxPublishContext>()
            .Register(
                IdentityMessageTypes.IdentityUserSynced,
                PublishIdentityUserSyncedAsync,
                PublishIdentityUserSyncedDeadLetterAsync);
    }

    private static async Task PublishIdentityUserSyncedAsync(
        OutboxPublishContext context,
        CancellationToken cancellationToken)
    {
        var message = DeserializeIdentityUserSynced(context.OutboxMessage.Payload);
        await context.Publisher.PublishAsync(context.Options.Topic, message.UserId.ToString(), message, cancellationToken);
    }

    private static async Task PublishIdentityUserSyncedDeadLetterAsync(
        OutboxPublishContext context,
        string error,
        CancellationToken cancellationToken)
    {
        var message = DeserializeIdentityUserSynced(context.OutboxMessage.Payload);

        await context.Publisher.PublishAsync(
            context.Options.DeadLetterTopic,
            message.UserId.ToString(),
            KafkaEnvelopeFactory.CreateDeadLetterEnvelope<IdentityUserSyncedDeadLetterEnvelope, IdentityUserSynced>(
                message,
                context.OutboxMessage.MessageType,
                context.OutboxMessage.RetryCount,
                error,
                message.OccurredAt,
                Clock.Now,
                context.OutboxMessage.Id),
            cancellationToken);
    }

    private static IdentityUserSynced DeserializeIdentityUserSynced(string payload)
        => JsonSerializer.Deserialize<IdentityUserSynced>(payload, JsonOptions)
            ?? throw new InvalidOperationException("IdentityUserSynced payload is invalid.");

}

public sealed class ClaimedOutboxMessage
{
    public Guid Id { get; init; }
    public string MessageType { get; init; } = string.Empty;
    public string Payload { get; init; } = string.Empty;
    public DateTime? ProcessedAt { get; init; }
    public DateTime? NextRetryAt { get; init; }
    public string? Error { get; init; }
    public int RetryCount { get; set; }
    public DateTime CreatedAt { get; init; }
}

internal sealed record OutboxPublishContext(
    IKafkaMessagePublisher Publisher,
    IdentityUserSyncedOptions Options,
    ClaimedOutboxMessage OutboxMessage);
