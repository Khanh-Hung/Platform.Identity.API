namespace Platform.Identity.API.Application.Abstractions.Messaging;

public interface IInboxStore
{
    Task<bool> ExistsAsync(Guid messageId, string consumerGroup, CancellationToken cancellationToken = default);
    Task MarkProcessedAsync(Guid messageId, string consumerGroup, string messageType, CancellationToken cancellationToken = default);
}
