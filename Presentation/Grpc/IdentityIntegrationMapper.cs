using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Identity.Grpc;

namespace Platform.Identity.API.Presentation.Grpc;

public static class IdentityIntegrationMapper
{
    public static GetUserEmailProfileData ToEmailProfile(this UserEmailProfile user)
    {
        return new GetUserEmailProfileData
        {
            Id = user.Id.ToString(),
            IdentityId = user.IdentityId.ToString(),
            UserName = user.UserName,
            Email = user.Email
        };
    }
}
