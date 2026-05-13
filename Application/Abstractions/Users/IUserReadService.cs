using Platform.Identity.API.Application.Features.Users.Responses;

namespace Platform.Identity.API.Application.Abstractions.Users;

public interface IUserReadService
{
    Task<UserResponse?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<CurrentUserResponse?> GetCurrentUserAsync(Guid identityId, CancellationToken cancellationToken);
    Task<UserEmailProfile?> GetUserEmailProfileAsync(Guid userId, CancellationToken cancellationToken);
}
