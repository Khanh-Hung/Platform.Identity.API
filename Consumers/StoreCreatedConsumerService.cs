using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platform.Application.Abstractions.Data;
using Platform.BuildingBlocks.DateTimes;
using Platform.Contracts.Messages.Stores;
using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Identity.API.Application.Abstractions.Messaging;
using Platform.Identity.API.Infrastructure.Configurations;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.Messaging.Abstractions;
using Platform.Messaging.Helpers;
using Platform.Messaging.Hosting;
using Platform.Messaging.Models;

namespace Platform.Identity.API.Consumers;

public sealed class StoreCreatedConsumerService
    : KafkaJsonConsumerWithPersistentRetryBase<StoreCreated, StoreCreatedConsumerOptions>
{
    private static readonly TimeSpan RetryClaimLeaseDuration = TimeSpan.FromMinutes(5);

    public StoreCreatedConsumerService(
        IServiceScopeFactory scopeFactory,
        IOptions<StoreCreatedConsumerOptions> consumerOptions,
        IKafkaConsumerFactory consumerFactory,
        IKafkaMessagePublisher publisher,
        ILogger<StoreCreatedConsumerService> logger)
        : base(scopeFactory, consumerOptions, consumerFactory, publisher, logger)
    {
    }

    protected override bool IsMessageValid(StoreCreated message)
        => message.MessageId != Guid.Empty
            && message.UserId != Guid.Empty
            && message.StoreId != Guid.Empty;

    protected override string InvalidPayloadErrorMessage => "Invalid StoreCreated message payload.";

    protected override string? GetMessageKey(StoreCreated message)
        => message.UserId != Guid.Empty ? message.UserId.ToString() : null;

    protected override DateTime GetOccurredAt(StoreCreated message, DateTime failedAt)
        => message.OccurredAt == default ? failedAt : message.OccurredAt;

    protected override async Task StoreRetryAsync(
        KafkaMessageContext<StoreCreated> context,
        string error,
        int retryCount,
        CancellationToken cancellationToken)
    {
        using var scope = ScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var retryEnvelope = CreateRetryEnvelope(context, error, retryCount);
        var payload = System.Text.Json.JsonSerializer.Serialize(retryEnvelope, SerializerOptions);
        var nextAttemptAt = retryEnvelope.NextAttemptAt ?? Clock.Now;

        await KafkaRetryStoreHelper.UpsertAsync(
            dbContext,
            dbContext.StoreCreatedRetryMessages.Where(
                x => x.MessageId == context.Message.MessageId && x.ConsumerGroup == ConsumerOptions.GroupId),
            () => new StoreCreatedRetryMessageModel
            {
                MessageId = context.Message.MessageId,
                UserId = context.Message.UserId,
                StoreId = context.Message.StoreId,
                ConsumerGroup = ConsumerOptions.GroupId,
                Payload = payload,
                RetryCount = retryEnvelope.RetryCount,
                NextAttemptAt = nextAttemptAt
            },
            existingRetry =>
            {
                existingRetry.UserId = context.Message.UserId;
                existingRetry.StoreId = context.Message.StoreId;
                existingRetry.Payload = payload;
                existingRetry.RetryCount = retryEnvelope.RetryCount;
                existingRetry.NextAttemptAt = nextAttemptAt;
            },
            cancellationToken);
    }

    protected override async Task<bool> ProcessDueRetryMessageAsync(CancellationToken cancellationToken)
    {
        using var scope = ScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        return await KafkaPersistedRetryProcessor.ProcessDueRetryMessageAsync<StoreCreated, ClaimedKafkaRetryMessage>(
            token => ClaimDueRetryMessageAsync(dbContext, token),
            retryRecord => retryRecord.Id,
            retryRecord => retryRecord.Payload,
            (retryRecordId, token) => KafkaRetryStoreHelper.DeleteByIdAsync(
                dbContext,
                dbContext.StoreCreatedRetryMessages,
                retryRecordId,
                token),
            (retryRecordId, updatedEnvelope, token) => KafkaRetryStoreHelper.UpdateEnvelopeByIdAsync(
                dbContext,
                dbContext.StoreCreatedRetryMessages,
                retryRecordId,
                updatedEnvelope,
                SerializerOptions,
                token),
            ProcessMessageAsync,
            CreateRetryEnvelope,
            new KafkaPersistedRetryBehavior<StoreCreated>
            {
                IsPayloadValid = IsMessageValid,
                KeySelector = message => message.UserId != Guid.Empty ? message.UserId.ToString() : null,
                CreateInvalidPersistedEnvelope = () =>
                {
                    var now = Clock.Now;
                    return KafkaEnvelopeFactory.CreateInvalidRetryEnvelope(
                        new StoreCreated(),
                        string.Empty,
                        "Invalid persisted retry payload.",
                        now,
                        now,
                        null,
                        null);
                }
            },
            Publisher,
            ConsumerOptions,
            cancellationToken);
    }

    private Task<ClaimedKafkaRetryMessage?> ClaimDueRetryMessageAsync(
        IdentityDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var now = Clock.Now;
        return KafkaRetryLeaseHelper.ClaimSingleAsync(
            dbContext,
            dbContext.StoreCreatedRetryMessages
                .Where(x => !x.IsSoftDeleted
                    && x.ConsumerGroup == ConsumerOptions.GroupId
                    && x.NextAttemptAt <= now)
                .OrderBy(x => x.NextAttemptAt)
                .ThenBy(x => x.CreatedAt),
            x => x.CreatedAt,
            (x, leaseUntil) => x.NextAttemptAt = leaseUntil,
            RetryClaimLeaseDuration,
            "StoreCreatedRetryMessages",
            """AND candidate."ConsumerGroup" = @consumerGroup""",
            command => DbCommandParameterHelper.AddParameter(command, "@consumerGroup", ConsumerOptions.GroupId),
            cancellationToken);
    }

    protected override async Task<KafkaMessageProcessResult> ProcessMessageAsync(
        StoreCreated message,
        CancellationToken cancellationToken)
    {
        using var scope = ScopeFactory.CreateScope();
        var inboxStore = scope.ServiceProvider.GetRequiredService<IInboxStore>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        if (await inboxStore.ExistsAsync(message.MessageId, ConsumerOptions.GroupId, cancellationToken))
        {
            Logger.LogInformation("StoreCreated event {MessageId} has already been processed by consumer group {GroupId}.", message.MessageId, ConsumerOptions.GroupId);
            return KafkaMessageProcessResult.Success();
        }

        var keycloakAdminClient = scope.ServiceProvider.GetRequiredService<IKeycloakAdminClient>();
        try
        {
            Logger.LogInformation("Processing StoreCreated event for user {UserId}, store {StoreId}", message.UserId, message.StoreId);
            await keycloakAdminClient.SetUserAttributeAsync(message.UserId, "hasStore", "true", cancellationToken);
            
            await inboxStore.MarkProcessedAsync(
                message.MessageId,
                ConsumerOptions.GroupId,
                "StoreCreated",
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            Logger.LogInformation("Successfully updated hasStore attribute to Keycloak user {UserId} and marked message {MessageId} as processed in Inbox", message.UserId, message.MessageId);
            return KafkaMessageProcessResult.Success();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to update Keycloak user attribute for user {UserId}", message.UserId);
            return KafkaMessageProcessResult.Failure(new[] { ex.Message });
        }
    }
}
