using Grpc.Core;
using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Identity.Grpc;

namespace Platform.Identity.API.Presentation.Grpc;

public sealed class IdentityIntegrationService : IdentityIntegration.IdentityIntegrationBase
{
    private readonly IUserReadService _userReadService;

    public IdentityIntegrationService(IUserReadService userReadService)
    {
        _userReadService = userReadService;
    }

    public override async Task<GetUserEmailProfileResponse> GetUserEmailProfile(
        GetUserEmailProfileRequest request,
        ServerCallContext context)
    {
        if (!Guid.TryParse(request.UserId, out var userId))
            return IdentityIntegrationResponses.FailureGetUserEmailProfile("Invalid user id.");

        var user = await _userReadService.GetUserEmailProfileAsync(userId, context.CancellationToken);

        if (user is null)
            return IdentityIntegrationResponses.FailureGetUserEmailProfile("User not found.");

        return IdentityIntegrationResponses.SuccessGetUserEmailProfile(user.ToEmailProfile());
    }
}
