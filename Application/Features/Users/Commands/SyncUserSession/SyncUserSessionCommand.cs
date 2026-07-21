using Application.Messaging;
using Identity.API.Application.Features.Users.Responses;
using MediatR;

namespace Identity.API.Application.Features.Users.Commands.SyncUserSession;

public sealed class SyncUserSessionCommand : ICommand<UserResponse>, IHasPreCommitEvent
{
    public List<INotification> PreCommitEvents { get; } = [];
}
