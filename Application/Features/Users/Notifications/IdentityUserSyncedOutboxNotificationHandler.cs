using MediatR;
using Platform.Identity.API.Application.Abstractions.Messaging;

namespace Platform.Identity.API.Application.Features.Users.Notifications;

public sealed class IdentityUserSyncedOutboxNotificationHandler : INotificationHandler<IdentityUserSyncedOutboxNotification>
{
    private readonly IOutboxWriter _outboxWriter;

    public IdentityUserSyncedOutboxNotificationHandler(IOutboxWriter outboxWriter)
    {
        _outboxWriter = outboxWriter;
    }

    public async Task Handle(IdentityUserSyncedOutboxNotification notification, CancellationToken cancellationToken)
    {
        await _outboxWriter.EnqueueUserSyncedAsync(notification.Message, cancellationToken);
    }
}
