using Platform.Common.Grpc;
using Platform.Identity.Grpc;

namespace Platform.Identity.API.Presentation.Grpc;

public static class IdentityIntegrationResponses
{
    public static GetUserEmailProfileResponse FailureGetUserEmailProfile(string errorMessage)
        => new()
        {
            Status = ResponseStatusExtensions.Failure(errorMessage)
        };

    public static GetUserEmailProfileResponse SuccessGetUserEmailProfile(GetUserEmailProfileData data)
        => new()
        {
            Status = ResponseStatusExtensions.Success(),
            Data = data
        };
}
