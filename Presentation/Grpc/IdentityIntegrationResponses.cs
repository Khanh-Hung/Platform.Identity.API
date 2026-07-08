using Platform.Common.Grpc;
using Platform.Identity.Grpc;

namespace Platform.Identity.API.Presentation.Grpc;

public static class IdentityIntegrationResponses
{
    public static CheckUserExistsResponse FailureCheckUserExists(string errorMessage)
        => new()
        {
            Status = ResponseStatusExtensions.Failure(errorMessage),
            Exists = false
        };

    public static CheckUserExistsResponse SuccessCheckUserExists(bool exists)
        => new()
        {
            Status = ResponseStatusExtensions.Success(),
            Exists = exists
        };
}
