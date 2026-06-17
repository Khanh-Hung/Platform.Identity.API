using Platform.Application.Abstractions.Data;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.Users.Constants;
using Platform.Identity.API.Application.Features.Users.Mappers;
using Platform.Identity.API.Application.Features.Users.Notifications;
using Platform.Identity.API.Application.Features.Users.Responses;
using Platform.Identity.API.Domain;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.SystemContext.Abstractions;

namespace Platform.Identity.API.Application.Features.Users.Commands.SyncUserSession;

public sealed class SyncUserSessionHandler : ICommandHandler<SyncUserSessionCommand, UserResponse>
{
    private readonly IUserContext _userContext;
    private readonly IUnitOfWork _unitOfWork;

    public SyncUserSessionHandler(
        IUserContext userContext,
        IUnitOfWork unitOfWork)
    {
        _userContext = userContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserResponse>> Handle(SyncUserSessionCommand command, CancellationToken cancellationToken)
    {
        var identityId = _userContext.UserId;
        if (identityId is null)
            return Result<UserResponse>.Failure(StatusCodes.Status401Unauthorized, UserErrorMessages.CurrentUserInvalid);

        if (string.IsNullOrWhiteSpace(_userContext.UserName) || string.IsNullOrWhiteSpace(_userContext.Email))
            return Result<UserResponse>.Failure(StatusCodes.Status401Unauthorized, UserErrorMessages.CurrentUserTokenDataInvalid);

        var userModel = await _unitOfWork.GetRepository<UserModel>()
            .FindAsync(x => x.IdentityId == identityId.Value, false, cancellationToken);

        User user;
        var shouldPublishUserSyncedEvent = false;
        if (userModel is null)
        {
            user = User.Create(identityId.Value, _userContext.UserName, _userContext.Email);
            await _unitOfWork.GetRepository<UserModel>().AddAsync(user.ToPersistence(), cancellationToken);
            shouldPublishUserSyncedEvent = true;
        }
        else
        {
            user = userModel.ToDomain();
            if (user.UserName != _userContext.UserName || user.Email != _userContext.Email)
            {
                user.SyncIdentity(_userContext.UserName, _userContext.Email);
                userModel.ApplyIdentityState(user);
                _unitOfWork.GetRepository<UserModel>().Update(userModel);
                shouldPublishUserSyncedEvent = true;
            }
        }

        if (shouldPublishUserSyncedEvent)
        {
            command.PreCommitEvents.Add(
                IdentityUserSyncedOutboxNotification.Create(identityId.Value, user.UserName, user.Email));
        }

        return Result<UserResponse>.Success(user.ToResponse());
    }
}
