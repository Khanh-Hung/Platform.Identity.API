using Application.Messaging;
using Identity.API.Application.Features.UserProfiles.Responses;

namespace Identity.API.Application.Features.UserProfiles.Commands.UpsertCurrentUserProfile;

public sealed class UpsertCurrentUserProfileCommand : ICommand<UserProfileResponse>
{
    public UpsertCurrentUserProfileRequest Request { get; }

    public UpsertCurrentUserProfileCommand(UpsertCurrentUserProfileRequest request)
    {
        Request = request;
    }
}
