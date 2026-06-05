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
        var handler = new SyncUserSessionHandler(new FakeUserContext { UserId = null }, unitOfWork, new FakeWalletClient());

        var result = await handler.Handle(new SyncUserSessionCommand(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(StatusCodes.Status401Unauthorized, result.StatusCode);
    }

    [Fact]
    public async Task Handle_WhenUserDoesNotExist_AddsNewUser()
    {
        var identityId = Guid.NewGuid();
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
            unitOfWork,
            new FakeWalletClient());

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
        var identityId = Guid.NewGuid();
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
            unitOfWork,
            new FakeWalletClient());

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal("new-name", user.UserName);
        Assert.Equal("new@example.com", user.Email);
        Assert.Single(command.PreCommitEvents);
    }

    [Fact]
    public async Task Handle_WhenWalletIntegrationIsUnavailable_Returns503()
    {
        var identityId = Guid.NewGuid();
        var repository = new FakeRepository<UserModel>();
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.RegisterRepository(repository);
        var handler = new SyncUserSessionHandler(
            new FakeUserContext
            {
                UserId = identityId,
                UserName = "hung",
                Email = "hung@example.com"
            },
            unitOfWork,
            new FakeWalletClient
            {
                Result = IntegrationResult<bool>.Failure(IntegrationErrorType.Unavailable, "Wallet service is unavailable.")
            });

        var result = await handler.Handle(new SyncUserSessionCommand(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
        Assert.Equal("Wallet service is unavailable.", Assert.Single(result.Errors));
    }

    [Fact]
    public async Task Handle_WhenWalletIntegrationIsMisconfigured_Returns503()
    {
        var identityId = Guid.NewGuid();
        var repository = new FakeRepository<UserModel>();
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.RegisterRepository(repository);
        var handler = new SyncUserSessionHandler(
            new FakeUserContext
            {
                UserId = identityId,
                UserName = "hung",
                Email = "hung@example.com"
            },
            unitOfWork,
            new FakeWalletClient
            {
                Result = IntegrationResult<bool>.Failure(IntegrationErrorType.InvalidConfiguration, "Wallet integration is not configured.")
            });

        var result = await handler.Handle(new SyncUserSessionCommand(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
        Assert.Equal("Wallet integration is not configured.", Assert.Single(result.Errors));
    }
}
