using Platform.Application.Abstractions.Data;
using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Identity.API.Application.Features.Users.Mappers;
using Platform.Identity.API.Application.Features.Users.Responses;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.Users.Services;

public sealed class UserReadService : IUserReadService
{
    private readonly IUnitOfWork _unitOfWork;

    public UserReadService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<UserResponse?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var userModel = await _unitOfWork
            .GetRepository<UserModel>()
            .FindAsync(x => x.Id == userId || x.IdentityId == userId, true, cancellationToken);

        return userModel?.ToResponse();
    }

    public async Task<CurrentUserResponse?> GetCurrentUserAsync(Guid identityId, CancellationToken cancellationToken)
    {
        var userModel = await _unitOfWork
            .GetRepository<UserModel>()
            .FindAsync(x => x.IdentityId == identityId, true, cancellationToken);

        return userModel?.ToCurrentUserResponse();
    }

    public async Task<UserEmailProfile?> GetUserEmailProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var userModel = await _unitOfWork
            .GetRepository<UserModel>()
            .FindAsync(x => x.Id == userId, true, cancellationToken);

        if (userModel is null)
            return null;

        return new UserEmailProfile
        {
            Id = userModel.Id,
            IdentityId = userModel.IdentityId,
            UserName = userModel.UserName,
            Email = userModel.Email,
            FirstName = userModel.FirstName,
            LastName = userModel.LastName
        };
    }
}
