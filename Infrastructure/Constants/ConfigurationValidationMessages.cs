namespace Platform.Identity.API.Infrastructure.Constants;

public static class ConfigurationValidationMessages
{
    public const string KeycloakUserRegisteredTopicRequired = "Messaging:KeycloakUserRegistered:Topic is required.";
    public const string KeycloakUserRegisteredDeadLetterTopicRequired = "Messaging:KeycloakUserRegistered:DeadLetterTopic is required.";
    public const string KeycloakUserRegisteredGroupIdRequired = "Messaging:KeycloakUserRegistered:GroupId is required.";
    public const string KeycloakUserRegisteredMaxRetryCountInvalid = "Messaging:KeycloakUserRegistered:MaxRetryCount must be greater than zero.";
    public const string KeycloakUserRegisteredBaseRetryDelayInvalid = "Messaging:KeycloakUserRegistered:BaseRetryDelaySeconds must be greater than zero.";
    public const string KeycloakUserRegisteredMaxRetryDelayInvalid = "Messaging:KeycloakUserRegistered:MaxRetryDelaySeconds must be greater than zero.";
    public const string KeycloakUserRegisteredRetryDelayRangeInvalid = "Messaging:KeycloakUserRegistered:MaxRetryDelaySeconds must be greater than or equal to BaseRetryDelaySeconds.";
    public const string IdentityUserSyncedTopicRequired = "Messaging:IdentityUserSynced:Topic is required.";
    public const string IdentityUserSyncedDeadLetterTopicRequired = "Messaging:IdentityUserSynced:DeadLetterTopic is required.";
    public const string IdentityUserSyncedMaxRetryCountInvalid = "Messaging:IdentityUserSynced:MaxRetryCount must be greater than zero.";
    public const string OutboxDispatchIntervalInvalid = "Messaging:Outbox:DispatchIntervalSeconds must be greater than zero.";
    public const string OutboxBaseRetryDelayInvalid = "Messaging:Outbox:BaseRetryDelaySeconds must be greater than zero.";
    public const string OutboxMaxRetryDelayInvalid = "Messaging:Outbox:MaxRetryDelaySeconds must be greater than zero.";
    public const string OutboxCleanupIntervalInvalid = "Messaging:Outbox:CleanupIntervalMinutes must be greater than zero.";
    public const string OutboxProcessedRetentionInvalid = "Messaging:Outbox:ProcessedRetentionDays must be greater than zero.";
    public const string OutboxCleanupBatchSizeInvalid = "Messaging:Outbox:CleanupBatchSize must be greater than zero.";
}
