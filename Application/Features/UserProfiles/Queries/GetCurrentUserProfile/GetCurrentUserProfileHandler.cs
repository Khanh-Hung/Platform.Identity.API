using Platform.Application.Abstractions.Data;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.UserProfiles.Mappers;
using Platform.Identity.API.Application.Features.UserProfiles.Responses;
using Platform.Identity.API.Application.Features.Users.Constants;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.SystemContext.Abstractions;

namespace Platform.Identity.API.Application.Features.UserProfiles.Queries.GetCurrentUserProfile;

public sealed class GetCurrentUserProfileHandler : IQueryHandler<GetCurrentUserProfileQuery, UserProfileResponse>
{
    private readonly IUserContext _userContext;
    private readonly IUnitOfWork _unitOfWork;

    public GetCurrentUserProfileHandler(IUserContext userContext, IUnitOfWork unitOfWork)
    {
        _userContext = userContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserProfileResponse>> Handle(GetCurrentUserProfileQuery query, CancellationToken cancellationToken)
    {
        if (!_userContext.IsAuthenticated || _userContext.UserId is null)
            return Result<UserProfileResponse>.Failure(StatusCodes.Status401Unauthorized, UserErrorMessages.CurrentUserInvalid);

        var userModel = await _unitOfWork
            .GetRepository<UserModel>()
            .FindAsync(
                x => x.IdentityId == _userContext.UserId.Value,
                true,
                cancellationToken,
                x => x.Profile!);

        if (userModel is null)
            return Result<UserProfileResponse>.Failure(StatusCodes.Status404NotFound, UserErrorMessages.UserProfileNotFound);

        if (userModel.Profile is null)
            return Result<UserProfileResponse>.Failure(StatusCodes.Status404NotFound, "User profile details not found.");

        return Result<UserProfileResponse>.Success(userModel.Profile.ToResponse());
    }
}
