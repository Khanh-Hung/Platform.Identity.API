using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Platform.BuildingBlocks.DateTimes;
using Platform.BuildingBlocks.Responses;
using Platform.Contracts.Messages.Identity;
using Platform.Messaging.Abstractions;
using Platform.Messaging.Helpers;
using Platform.Messaging.Hosting;
using Platform.Messaging.Models;
using Platform.Identity.API.Application.Features.Users.Commands.ProcessKeycloakUserRegisteredMessage;
using Platform.Identity.API.Infrastructure.Configurations;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Consumers;

public sealed class KeycloakUserRegisteredConsumerService
    : KafkaJsonConsumerWithPersistentRetryBase<IdentityUserRegistered, KeycloakUserRegisteredConsumerOptions>
{
    private static readonly TimeSpan RetryClaimLeaseDuration = TimeSpan.FromMinutes(5);

    public KeycloakUserRegisteredConsumerService(
        IServiceScopeFactory scopeFactory,
        IOptions<KeycloakUserRegisteredConsumerOptions> consumerOptions,
        IKafkaConsumerFactory consumerFactory,
        IKafkaMessagePublisher publisher,
        ILogger<KeycloakUserRegisteredConsumerService> logger)
        : base(scopeFactory, consumerOptions, consumerFactory, publisher, logger)
    {
    }

    protected override bool IsMessageValid(IdentityUserRegistered message)
        => message.MessageId != Guid.Empty
            && message.UserId != Guid.Empty
            && !string.IsNullOrWhiteSpace(message.UserName)
            && !string.IsNullOrWhiteSpace(message.Email);

    protected override string InvalidPayloadErrorMessage => "Invalid IdentityUserRegistered message payload.";

    protected override string? GetMessageKey(IdentityUserRegistered message)
        => message.UserId != Guid.Empty ? message.UserId.ToString() : null;

    protected override DateTime GetOccurredAt(IdentityUserRegistered message, DateTime failedAt)
        => message.OccurredAt == default ? failedAt : message.OccurredAt;

    protected override async Task StoreRetryAsync(
        KafkaMessageContext<IdentityUserRegistered> context,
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
            dbContext.KeycloakUserRegisteredRetryMessages.Where(
                x => x.MessageId == context.Message.MessageId && x.ConsumerGroup == ConsumerOptions.GroupId),
            () => new KeycloakUserRegisteredRetryMessageModel
            {
                MessageId = context.Message.MessageId,
                UserId = context.Message.UserId,
                ConsumerGroup = ConsumerOptions.GroupId,
                Payload = payload,
                RetryCount = retryEnvelope.RetryCount,
                NextAttemptAt = nextAttemptAt
            },
            existingRetry =>
            {
                existingRetry.UserId = context.Message.UserId;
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
        return await KafkaPersistedRetryProcessor.ProcessDueRetryMessageAsync<IdentityUserRegistered, ClaimedKafkaRetryMessage>(
            token => ClaimDueRetryMessageAsync(dbContext, token),
            retryRecord => retryRecord.Id,
            retryRecord => retryRecord.Payload,
            (retryRecordId, token) => KafkaRetryStoreHelper.DeleteByIdAsync(
                dbContext,
                dbContext.KeycloakUserRegisteredRetryMessages,
                retryRecordId,
                token),
            (retryRecordId, updatedEnvelope, token) => KafkaRetryStoreHelper.UpdateEnvelopeByIdAsync(
                dbContext,
                dbContext.KeycloakUserRegisteredRetryMessages,
                retryRecordId,
                updatedEnvelope,
                SerializerOptions,
                token),
            ProcessMessageAsync,
            CreateRetryEnvelope,
            new KafkaPersistedRetryBehavior<IdentityUserRegistered>
            {
                IsPayloadValid = IsMessageValid,
                KeySelector = message => message.UserId != Guid.Empty ? message.UserId.ToString() : null,
                CreateInvalidPersistedEnvelope = () =>
                {
                    var now = Clock.Now;
                    return KafkaEnvelopeFactory.CreateInvalidRetryEnvelope(
                        new IdentityUserRegistered(),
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
            dbContext.KeycloakUserRegisteredRetryMessages
                .Where(x => !x.IsSoftDeleted
                    && x.ConsumerGroup == ConsumerOptions.GroupId
                    && x.NextAttemptAt <= now)
                .OrderBy(x => x.NextAttemptAt)
                .ThenBy(x => x.CreatedAt),
            x => x.CreatedAt,
            (x, leaseUntil) => x.NextAttemptAt = leaseUntil,
            RetryClaimLeaseDuration,
            "KeycloakUserRegisteredRetryMessages",
            """AND candidate."ConsumerGroup" = @consumerGroup""",
            command => DbCommandParameterHelper.AddParameter(command, "@consumerGroup", ConsumerOptions.GroupId),
            cancellationToken);
    }

    protected override async Task<KafkaMessageProcessResult> ProcessMessageAsync(
        IdentityUserRegistered message,
        CancellationToken cancellationToken)
    {
        using var scope = ScopeFactory.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        try
        {
            var result = await sender.Send(
                new ProcessKeycloakUserRegisteredMessageCommand(
                    message.MessageId,
                    message.UserId,
                    message.UserName,
                    message.Email,
                    message.OccurredAt,
                    ConsumerOptions.GroupId,
                    message.FirstName,
                    message.LastName),
                cancellationToken);

            return result.IsSuccess
                ? KafkaMessageProcessResult.Success()
                : KafkaMessageProcessResult.Failure(result.Errors);
        }
        catch (DbUpdateException)
        {
            if (await IsMessageAlreadyAppliedAsync(message, cancellationToken))
            {
                Logger.LogInformation(
                    "Detected concurrent duplicate identity registration processing for message {MessageId}; treating as success.",
                    message.MessageId);
                return KafkaMessageProcessResult.Success();
            }

            throw;
        }
    }

    private async Task<bool> IsMessageAlreadyAppliedAsync(
        IdentityUserRegistered message,
        CancellationToken cancellationToken)
    {
        using var scope = ScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var userExists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(x => x.IdentityId == message.UserId, cancellationToken);
        if (!userExists)
            return false;

        return await dbContext.InboxMessages
            .AsNoTracking()
            .AnyAsync(
                x => x.MessageId == message.MessageId
                    && x.ConsumerGroup == ConsumerOptions.GroupId,
                cancellationToken);
    }
}
