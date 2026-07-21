using Microsoft.AspNetCore.Authorization;
using Identity.API.Presentation.Http;
using Xunit;

namespace Identity.API.Tests.Presentation.Http;

public sealed class IdentityAuthorizationMetadataTests
{
    [Fact]
    public void UsersController_DefaultsToAuthorize()
    {
        Assert.NotNull(typeof(UsersController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .SingleOrDefault());
    }

    [Fact]
    public void AssignRealmRole_RequiresAdminRole()
    {
        var method = typeof(UsersController).GetMethod(nameof(UsersController.AssignRealmRole));

        Assert.NotNull(method);
        var attribute = Assert.Single(method!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Cast<AuthorizeAttribute>());
        Assert.Equal("admin", attribute.Roles);
    }
}
