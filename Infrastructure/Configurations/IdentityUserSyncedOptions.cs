namespace Platform.Identity.API.Infrastructure.Configurations;

public sealed class IdentityUserSyncedOptions
{
    public string Topic { get; set; } = string.Empty;
    public string DeadLetterTopic { get; set; } = string.Empty;
    public int? MaxRetryCount { get; set; }
}
