using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.Users.Constants;
using Platform.Identity.API.Application.Features.Users.Responses;
using Platform.SystemContext.Abstractions;

namespace Platform.Identity.API.Application.Features.Users.Queries.GetCurrentUser;

public sealed class GetCurrentUserHandler : IQueryHandler<GetCurrentUserQuery, CurrentUserResponse>
{
    private readonly IUserContext _userContext;
    private readonly IUserReadService _userReadService;

    public GetCurrentUserHandler(IUserContext userContext, IUserReadService userReadService)
    {
        _userContext = userContext;
        _userReadService = userReadService;
    }

    public async Task<Result<CurrentUserResponse>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        if (!_userContext.IsAuthenticated || _userContext.UserId is null)
            return Result<CurrentUserResponse>.Failure(StatusCodes.Status401Unauthorized, UserErrorMessages.CurrentUserInvalid);

        if (string.IsNullOrWhiteSpace(_userContext.UserName) || string.IsNullOrWhiteSpace(_userContext.Email))
            return Result<CurrentUserResponse>.Failure(StatusCodes.Status401Unauthorized, UserErrorMessages.CurrentUserTokenDataInvalid);

        var user = await _userReadService.GetCurrentUserAsync(_userContext.UserId.Value, cancellationToken);

        if (user is null)
            return Result<CurrentUserResponse>.Failure(StatusCodes.Status404NotFound, UserErrorMessages.UserProfileNotFound);

        return Result<CurrentUserResponse>.Success(user);
    }
}
