namespace Platform.Identity.API.Application.Abstractions.Users;

public interface IKeycloakAdminClient
{
    Task AssignRealmRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken);
}
