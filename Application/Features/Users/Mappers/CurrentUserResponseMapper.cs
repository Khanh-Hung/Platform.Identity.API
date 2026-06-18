using Platform.Identity.API.Application.Features.Users.Responses;
using Platform.Identity.API.Domain;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.Users.Mappers;

public static class CurrentUserResponseMapper
{
    public static CurrentUserResponse ToCurrentUserResponse(this User user)
    {
        return new CurrentUserResponse
        {
            Id = user.Id,
            IdentityId = user.IdentityId,
            UserName = user.UserName,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            CreatedAt = user.CreatedAt
        };
    }

    public static CurrentUserResponse ToCurrentUserResponse(this UserModel user)
    {
        return new CurrentUserResponse
        {
            Id = user.Id,
            IdentityId = user.IdentityId,
            UserName = user.UserName,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            CreatedAt = user.CreatedAt
        };
    }
}
