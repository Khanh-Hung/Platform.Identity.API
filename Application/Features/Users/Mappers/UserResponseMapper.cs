using Identity.API.Application.Features.Users.Responses;
using Identity.API.Domain;
using Identity.API.Infrastructure.Persistence.Models;

namespace Identity.API.Application.Features.Users.Mappers;

public static class UserResponseMapper
{
    public static UserResponse ToResponse(this User user)
    {
        return new UserResponse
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

    public static UserResponse ToResponse(this UserModel user)
    {
        return new UserResponse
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
