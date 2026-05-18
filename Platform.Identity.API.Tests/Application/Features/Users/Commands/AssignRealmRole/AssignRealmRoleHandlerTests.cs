using Platform.Identity.API.Application.Features.Users.Commands.AssignRealmRole;
using Platform.Identity.API.Tests.Testing;
using Xunit;

namespace Platform.Identity.API.Tests.Application.Features.Users.Commands.AssignRealmRole;

public sealed class AssignRealmRoleHandlerTests
{
    [Fact]
    public async Task Handle_TrimsRoleNameBeforeCallingKeycloak()
    {
        var client = new FakeKeycloakAdminClient();
        var handler = new AssignRealmRoleHandler(client);
        var userId = Guid.NewGuid();

        var result = await handler.Handle(new AssignRealmRoleCommand(new AssignRealmRoleRequest
        {
            UserId = userId,
            RoleName = "  admin  "
        }), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(userId, client.LastUserId);
        Assert.Equal("admin", client.LastRoleName);
        Assert.Equal("admin", result.Value.RoleName);
    }
}
