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
        var userId = Guid.CreateVersion7();

        var result = await handler.Handle(new AssignRealmRoleCommand(new AssignRealmRoleRequest
        {
            UserId = userId,
            RoleName = "  user  "
        }), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(userId, client.LastUserId);
        Assert.Equal("user", client.LastRoleName);
        Assert.Equal("user", result.Value.RoleName);
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("ADMIN")]
    [InlineData("  admin  ")]
    public async Task Handle_ReturnsFailure_WhenRoleIsAdmin(string adminRole)
    {
        var client = new FakeKeycloakAdminClient();
        var handler = new AssignRealmRoleHandler(client);
        var userId = Guid.CreateVersion7();

        var result = await handler.Handle(new AssignRealmRoleCommand(new AssignRealmRoleRequest
        {
            UserId = userId,
            RoleName = adminRole
        }), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
        Assert.Contains("Assigning the admin role is not allowed.", result.Errors);
    }
}
