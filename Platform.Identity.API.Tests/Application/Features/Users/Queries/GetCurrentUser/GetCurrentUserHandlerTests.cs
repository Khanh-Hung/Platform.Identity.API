using Microsoft.AspNetCore.Http;
using Platform.BuildingBlocks.Responses;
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
                UserId = Guid.CreateVersion7(),
                IsAuthenticated = true,
                UserName = null,
                Email = "hung@example.com"
            },
            new FakeUserReadService(),
            new FakeSender());

        var result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(StatusCodes.Status401Unauthorized, result.StatusCode);
    }

    [Fact]
    public async Task Handle_WhenProfileIsMissing_Returns404()
    {
        var identityId = Guid.CreateVersion7();
        var handler = new GetCurrentUserHandler(
            new FakeUserContext
            {
                UserId = identityId,
                IsAuthenticated = true,
                UserName = "hung",
                Email = "hung@example.com"
            },
            new FakeUserReadService(),
            new FakeSender
            {
                SyncUserSessionResult = Result<UserResponse>.Failure(StatusCodes.Status404NotFound, "User profile not found.")
            });

        var result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(StatusCodes.Status404NotFound, result.StatusCode);
    }

    [Fact]
    public async Task Handle_WhenProfileIsMissing_SyncsSessionAndReturnsCurrentUser()
    {
        var identityId = Guid.CreateVersion7();
        var response = new CurrentUserResponse
        {
            Id = Guid.CreateVersion7(),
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
            new FakeUserReadServiceSequence(null, response),
            new FakeSender());

        var result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(identityId, result.Value.IdentityId);
    }

    [Fact]
    public async Task Handle_WhenProfileExists_ReturnsCurrentUserWithoutSync()
    {
        var identityId = Guid.CreateVersion7();
        var response = new CurrentUserResponse
        {
            Id = Guid.CreateVersion7(),
            IdentityId = identityId,
            UserName = "hung",
            Email = "hung@example.com"
        };
        var sender = new FakeSender();
        var handler = new GetCurrentUserHandler(
            new FakeUserContext
            {
                UserId = identityId,
                IsAuthenticated = true,
                UserName = "hung",
                Email = "hung@example.com"
            },
            new FakeUserReadService { CurrentUser = response },
            sender);

        var result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(identityId, result.Value.IdentityId);
        Assert.Equal(0, sender.SyncUserSessionCallCount);
    }

    private sealed class FakeUserReadServiceSequence : Platform.Identity.API.Application.Abstractions.Users.IUserReadService
    {
        private readonly Queue<CurrentUserResponse?> _responses;

        public FakeUserReadServiceSequence(params CurrentUserResponse?[] responses)
        {
            _responses = new Queue<CurrentUserResponse?>(responses);
        }

        public Task<UserResponse?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken)
            => Task.FromResult<UserResponse?>(null);

        public Task<CurrentUserResponse?> GetCurrentUserAsync(Guid identityId, CancellationToken cancellationToken)
        {
            var response = _responses.Count > 0 ? _responses.Dequeue() : null;
            return Task.FromResult(response);
        }

        public Task<Platform.Identity.API.Application.Abstractions.Users.UserEmailProfile?> GetUserEmailProfileAsync(Guid userId, CancellationToken cancellationToken)
            => Task.FromResult<Platform.Identity.API.Application.Abstractions.Users.UserEmailProfile?>(null);
    }
}
