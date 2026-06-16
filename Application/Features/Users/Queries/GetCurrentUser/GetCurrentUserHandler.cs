using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.Users.Commands.SyncUserSession;
using Platform.Identity.API.Application.Features.Users.Constants;
using Platform.Identity.API.Application.Features.Users.Responses;
using Platform.SystemContext.Abstractions;
using MediatR;

namespace Platform.Identity.API.Application.Features.Users.Queries.GetCurrentUser;

public sealed class GetCurrentUserHandler : IQueryHandler<GetCurrentUserQuery, CurrentUserResponse>
{
    private readonly IUserContext _userContext;
    private readonly ISender _sender;
    private readonly IUserReadService _userReadService;

    public GetCurrentUserHandler(IUserContext userContext, IUserReadService userReadService, ISender sender)
    {
        _userContext = userContext;
        _userReadService = userReadService;
        _sender = sender;
    }

    public async Task<Result<CurrentUserResponse>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        if (!_userContext.IsAuthenticated || _userContext.UserId is null)
            return Result<CurrentUserResponse>.Failure(StatusCodes.Status401Unauthorized, UserErrorMessages.CurrentUserInvalid);

        if (string.IsNullOrWhiteSpace(_userContext.UserName) || string.IsNullOrWhiteSpace(_userContext.Email))
            return Result<CurrentUserResponse>.Failure(StatusCodes.Status401Unauthorized, UserErrorMessages.CurrentUserTokenDataInvalid);

        var user = await _userReadService.GetCurrentUserAsync(_userContext.UserId.Value, cancellationToken);
        if (user is not null)
            return Result<CurrentUserResponse>.Success(user);

        var syncResult = await _sender.Send(new SyncUserSessionCommand(), cancellationToken);
        if (!syncResult.IsSuccess)
            return Result<CurrentUserResponse>.Failure(syncResult.StatusCode ?? StatusCodes.Status400BadRequest, syncResult.Errors.ToArray());

        user = await _userReadService.GetCurrentUserAsync(_userContext.UserId.Value, cancellationToken);
        if (user is null)
            return Result<CurrentUserResponse>.Failure(StatusCodes.Status404NotFound, UserErrorMessages.UserProfileNotFound);

        return Result<CurrentUserResponse>.Success(user);
    }
}
