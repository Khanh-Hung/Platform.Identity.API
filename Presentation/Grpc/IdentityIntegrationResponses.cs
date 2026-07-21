using Common.Grpc;
using Identity.Grpc;

namespace Identity.API.Presentation.Grpc;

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
