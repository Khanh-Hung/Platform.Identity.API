namespace Platform.Identity.API.Application.Abstractions.Users;

public interface IKeycloakAdminClient
{
    Task AssignRealmRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken);
    Task SetUserAttributeAsync(Guid userId, string attributeName, string value, CancellationToken cancellationToken);
    Task<List<string>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken);
}
