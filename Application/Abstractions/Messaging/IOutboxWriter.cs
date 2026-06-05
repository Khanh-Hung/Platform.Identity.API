using Platform.Contracts.Messages.Identity;

namespace Platform.Identity.API.Application.Abstractions.Messaging;

public interface IOutboxWriter
{
    Task EnqueueUserSyncedAsync(IdentityUserSynced message, CancellationToken cancellationToken = default);
}
