using Platform.Identity.API.Application.Features.UserProfiles.Responses;
using Platform.Identity.API.Domain;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.UserProfiles.Mappers;

public static class UserProfileResponseMapper
{
    public static UserProfileResponse ToResponse(this UserProfile profile)
    {
        return new UserProfileResponse
        {
            Id = profile.Id,
            UserId = profile.UserId,
            DisplayName = profile.DisplayName,
            Bio = profile.Bio,
            Location = profile.Location,
            Gender = profile.Gender,
            DateOfBirth = profile.DateOfBirth,
            PhoneNumber = profile.PhoneNumber
        };
    }

    public static UserProfileResponse ToResponse(this UserProfileModel profile)
    {
        return new UserProfileResponse
        {
            Id = profile.Id,
            UserId = profile.UserId,
            DisplayName = profile.DisplayName,
            Bio = profile.Bio,
            Location = profile.Location,
            Gender = profile.Gender,
            DateOfBirth = profile.DateOfBirth,
            PhoneNumber = profile.PhoneNumber
        };
    }
}
