using Microsoft.AspNetCore.Http;
using Platform.Identity.API.Application.Features.Users.Queries.GetCurrentUser;
using Platform.Identity.API.Application.Features.Users.Responses;
using Platform.Identity.API.Tests.Testing;
using Xunit;

namespace Platform.Identity.API.Tests.Application.Features.Users.Queries.GetCurrentUser;

public sealed class GetCurrentUserHandlerTests
{
    [Fact]
    public async Task Handle_WhenTokenDataIsInvalid_Returns401()
    {
        var handler = new GetCurrentUserHandler(
            new FakeUserContext
            {
                UserId = Guid.NewGuid(),
                IsAuthenticated = true,
                UserName = null,
                Email = "hung@example.com"
            },
            new FakeUserReadService());

        var result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(StatusCodes.Status401Unauthorized, result.StatusCode);
    }

    [Fact]
    public async Task Handle_WhenProfileIsMissing_Returns404()
    {
        var identityId = Guid.NewGuid();
        var handler = new GetCurrentUserHandler(
            new FakeUserContext
            {
                UserId = identityId,
                IsAuthenticated = true,
                UserName = "hung",
                Email = "hung@example.com"
            },
            new FakeUserReadService());

        var result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(StatusCodes.Status404NotFound, result.StatusCode);
    }

    [Fact]
    public async Task Handle_WhenProfileExists_ReturnsCurrentUser()
    {
        var identityId = Guid.NewGuid();
        var response = new CurrentUserResponse
        {
            Id = Guid.NewGuid(),
            IdentityId = identityId,
            UserName = "hung",
            Email = "hung@example.com"
        };
        var handler = new GetCurrentUserHandler(
            new FakeUserContext
            {
                UserId = identityId,
                IsAuthenticated = true,
                UserName = "hung",
                Email = "hung@example.com"
            },
            new FakeUserReadService { CurrentUser = response });

        var result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(identityId, result.Value.IdentityId);
    }
}
