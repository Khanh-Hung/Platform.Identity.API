using Platform.Application.Messaging;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Abstractions.Users;

namespace Platform.Identity.API.Application.Features.Users.Commands.AssignRealmRole;

public sealed class AssignRealmRoleHandler : ICommandHandler<AssignRealmRoleCommand, AssignRealmRoleResponse>
{
    private readonly IKeycloakAdminClient _keycloakAdminClient;

    public AssignRealmRoleHandler(IKeycloakAdminClient keycloakAdminClient)
    {
        _keycloakAdminClient = keycloakAdminClient;
    }

    public async Task<Result<AssignRealmRoleResponse>> Handle(AssignRealmRoleCommand command, CancellationToken cancellationToken)
    {
        var roleName = command.Request.RoleName.Trim();

        if (roleName.Equals("admin", System.StringComparison.OrdinalIgnoreCase))
        {
            return Result<AssignRealmRoleResponse>.Failure(400, "Assigning the admin role is not allowed.");
        }

        await _keycloakAdminClient.AssignRealmRoleAsync(command.Request.UserId, roleName, cancellationToken);

        return Result<AssignRealmRoleResponse>.Success(new AssignRealmRoleResponse
        {
            UserId = command.Request.UserId,
            RoleName = roleName
        });
    }
}
