using MediatR;
using Platform.BuildingBlocks.DateTimes;
using Platform.Contracts.Messages.Identity;

namespace Platform.Identity.API.Application.Features.Users.Notifications;

public sealed class IdentityUserSyncedOutboxNotification : INotification
{
    public IdentityUserSynced Message { get; }

    public IdentityUserSyncedOutboxNotification(IdentityUserSynced message)
    {
        Message = message;
    }

    public static IdentityUserSyncedOutboxNotification Create(Guid userId, string userName, string email, string? firstName = null, string? lastName = null)
    {
        return new IdentityUserSyncedOutboxNotification(new IdentityUserSynced
        {
            MessageId = Guid.CreateVersion7(),
            UserId = userId,
            UserName = userName,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            OccurredAt = Clock.Now
        });
    }
}
