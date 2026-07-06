using Platform.Identity.API.Application.Features.Users.Services;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.Identity.API.Tests.Testing;
using Xunit;

namespace Platform.Identity.API.Tests.Application.Features.Users.Services;

public sealed class UserReadServiceTests
{
    [Fact]
    public async Task GetCurrentUserAsync_WhenUserExists_ReturnsMappedResponse()
    {
        var identityId = Guid.CreateVersion7();
        var repository = new FakeRepository<UserModel>(IdentityFixtures.CreateUserModel(
            identityId: identityId,
            userName: "hung",
            email: "hung@example.com",
            firstName: "Khanh",
            lastName: "Hung"));
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.RegisterRepository(repository);
        var service = new UserReadService(unitOfWork);

        var result = await service.GetCurrentUserAsync(identityId, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("hung", result.UserName);
        Assert.Equal("hung@example.com", result.Email);
        Assert.Equal("Khanh", result.FirstName);
        Assert.Equal("Hung", result.LastName);
    }

    [Fact]
    public async Task GetUserEmailProfileAsync_WhenUserMissing_ReturnsNull()
    {
        var repository = new FakeRepository<UserModel>();
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.RegisterRepository(repository);
        var service = new UserReadService(unitOfWork);

        var result = await service.GetUserEmailProfileAsync(Guid.CreateVersion7(), CancellationToken.None);

        Assert.Null(result);
    }
}
