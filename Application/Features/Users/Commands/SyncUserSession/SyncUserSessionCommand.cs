using Platform.Application.Messaging;
using Platform.Identity.API.Application.Features.Users.Responses;
using MediatR;

namespace Platform.Identity.API.Application.Features.Users.Commands.SyncUserSession;

public sealed class SyncUserSessionCommand : ICommand<UserResponse>, IHasPreCommitEvent
{
    public List<INotification> PreCommitEvents { get; } = [];
}
