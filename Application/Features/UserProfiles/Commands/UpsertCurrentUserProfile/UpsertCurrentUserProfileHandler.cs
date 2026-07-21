using Application.Abstractions.Data;
using Application.Messaging;
using BuildingBlocks.Responses;
using Identity.API.Application.Features.UserProfiles.Mappers;
using Identity.API.Application.Features.UserProfiles.Responses;
using Identity.API.Domain;
using Identity.API.Infrastructure.Persistence.Models;
using SystemContext.Abstractions;

namespace Identity.API.Application.Features.UserProfiles.Commands.UpsertCurrentUserProfile;

public sealed class UpsertCurrentUserProfileHandler : ICommandHandler<UpsertCurrentUserProfileCommand, UserProfileResponse>
{
    private readonly IUserContext _userContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpsertCurrentUserProfileHandler(IUserContext userContext, IUnitOfWork unitOfWork)
    {
        _userContext = userContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserProfileResponse>> Handle(UpsertCurrentUserProfileCommand command, CancellationToken cancellationToken)
    {
        if (!_userContext.IsAuthenticated || _userContext.UserId is null)
            return Result<UserProfileResponse>.Failure(StatusCodes.Status401Unauthorized, "Current user is invalid.");

        var userModel = await _unitOfWork
            .GetRepository<UserModel>()
            .FindAsync(
                x => x.IdentityId == _userContext.UserId.Value,
                true,
                cancellationToken);

        if (userModel is null)
            return Result<UserProfileResponse>.Failure(StatusCodes.Status404NotFound, "User profile not found. Please sync the session first.");

        var profileRepository = _unitOfWork.GetRepository<UserProfileModel>();
        var existingProfile = await profileRepository.FindAsync(
            x => x.UserId == userModel.Id,
            false,
            cancellationToken);

        var profile = new UserProfile(
            userModel.Id,
            command.Request.DisplayName,
            command.Request.Bio,
            command.Request.Location,
            command.Request.Gender,
            command.Request.DateOfBirth,
            command.Request.PhoneNumber);

        if (existingProfile is null)
        {
            await profileRepository.AddAsync(profile.ToPersistence(), cancellationToken);
        }
        else
        {
            existingProfile.ApplyDomainState(profile);
            profile = existingProfile.ToDomain();
        }

        return Result<UserProfileResponse>.Success(profile.ToResponse());
    }
}
