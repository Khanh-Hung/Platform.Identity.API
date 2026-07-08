using Grpc.Core;
using MediatR;
using Platform.Identity.API.Application.Features.Users.Queries.GetUserById;
using Platform.Identity.Grpc;

namespace Platform.Identity.API.Presentation.Grpc;

public sealed class IdentityIntegrationService : IdentityIntegration.IdentityIntegrationBase
{
    private readonly ISender _sender;

    public IdentityIntegrationService(ISender sender)
    {
        _sender = sender;
    }

    public override async Task<CheckUserExistsResponse> CheckUserExists(
        CheckUserExistsRequest request,
        ServerCallContext context)
    {
        if (!Guid.TryParse(request.UserId, out var userId))
            return IdentityIntegrationResponses.FailureCheckUserExists("Invalid user id format.");

        var result = await _sender.Send(new GetUserByIdQuery(userId), context.CancellationToken);
        var exists = result.IsSuccess && result.Value is not null;

        return IdentityIntegrationResponses.SuccessCheckUserExists(exists);
    }
}
