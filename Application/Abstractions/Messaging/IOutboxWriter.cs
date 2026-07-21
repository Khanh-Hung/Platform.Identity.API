using Contracts.Messages.Identity;

namespace Identity.API.Application.Abstractions.Messaging;

public interface IOutboxWriter
{
    Task EnqueueUserSyncedAsync(IdentityUserSynced message, CancellationToken cancellationToken = default);
}
