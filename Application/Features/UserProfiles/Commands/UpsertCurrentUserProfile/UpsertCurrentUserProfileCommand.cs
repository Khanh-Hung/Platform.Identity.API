using Platform.Application.Messaging;
using Platform.Identity.API.Application.Features.UserProfiles.Responses;

namespace Platform.Identity.API.Application.Features.UserProfiles.Commands.UpsertCurrentUserProfile;

public sealed class UpsertCurrentUserProfileCommand : ICommand<UserProfileResponse>
{
    public UpsertCurrentUserProfileRequest Request { get; }

    public UpsertCurrentUserProfileCommand(UpsertCurrentUserProfileRequest request)
    {
        Request = request;
    }
}
