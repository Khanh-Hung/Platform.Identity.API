using Platform.Contracts.Messages.Identity;

namespace Platform.Identity.API.Infrastructure.Messaging;

public sealed class IdentityUserSyncedDeadLetterEnvelope
{
    public IdentityUserSynced Payload { get; set; } = new();
    public string MessageType { get; set; } = string.Empty;
    public int RetryCount { get; set; }
    public string LastError { get; set; } = string.Empty;
    public DateTime FailedAtUtc { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public Guid OutboxMessageId { get; set; }
}
