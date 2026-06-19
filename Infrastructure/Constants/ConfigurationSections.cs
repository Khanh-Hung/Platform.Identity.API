namespace Platform.Identity.API.Infrastructure.Constants;

public static class ConfigurationSections
{
    public const string KeycloakUserRegisteredMessaging = "Messaging:KeycloakUserRegistered";
    public const string IdentityUserSyncedMessaging = "Messaging:IdentityUserSynced";
    public const string StoreCreatedMessaging = "Messaging:StoreCreated";
    public const string OutboxProcessing = "Messaging:Outbox";
}
