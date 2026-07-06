using Microsoft.AspNetCore.Http;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.Users.Commands.SyncUserSession;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.Identity.API.Tests.Testing;
using Xunit;

namespace Platform.Identity.API.Tests.Application.Features.Users.Commands.SyncUserSession;

public sealed class SyncUserSessionHandlerTests
{
    [Fact]
    public async Task Handle_WhenUserIsMissing_Returns401()
    {
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.RegisterRepository(new FakeRepository<UserModel>());
        var handler = new SyncUserSessionHandler(new FakeUserContext { UserId = null }, unitOfWork);

        var result = await handler.Handle(new SyncUserSessionCommand(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(StatusCodes.Status401Unauthorized, result.StatusCode);
    }

    [Fact]
    public async Task Handle_WhenUserDoesNotExist_AddsNewUser()
    {
        var identityId = Guid.CreateVersion7();
        var repository = new FakeRepository<UserModel>();
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.RegisterRepository(repository);
        var command = new SyncUserSessionCommand();
        var handler = new SyncUserSessionHandler(
            new FakeUserContext
            {
                UserId = identityId,
                UserName = "hung",
                Email = "hung@example.com"
            },
            unitOfWork);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.AddCallCount);
        var created = Assert.Single(repository.Entities);
        Assert.Equal(identityId, created.IdentityId);
        Assert.Single(command.PreCommitEvents);
    }

    [Fact]
    public async Task Handle_WhenIdentityDataChanged_UpdatesExistingUser()
    {
        var identityId = Guid.CreateVersion7();
        var user = IdentityFixtures.CreateUserModel(identityId: identityId, userName: "old-name", email: "old@example.com");
        var repository = new FakeRepository<UserModel>(user);
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.RegisterRepository(repository);
        var command = new SyncUserSessionCommand();
        var handler = new SyncUserSessionHandler(
            new FakeUserContext
            {
                UserId = identityId,
                UserName = "new-name",
                Email = "new@example.com"
            },
            unitOfWork);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal("new-name", user.UserName);
        Assert.Equal("new@example.com", user.Email);
        Assert.Single(command.PreCommitEvents);
    }

    [Fact]
    public async Task Handle_WhenIdentityDataIsUnchanged_DoesNotQueueOutboxEvent()
    {
        var identityId = Guid.CreateVersion7();
        var user = IdentityFixtures.CreateUserModel(identityId: identityId, userName: "hung", email: "hung@example.com");
        var repository = new FakeRepository<UserModel>(user);
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.RegisterRepository(repository);
        var command = new SyncUserSessionCommand();
        var handler = new SyncUserSessionHandler(
            new FakeUserContext
            {
                UserId = identityId,
                UserName = "hung",
                Email = "hung@example.com"
            },
            unitOfWork);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Empty(command.PreCommitEvents);
    }

}
