using Platform.Identity.API.Domain;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.UserProfiles.Mappers;

public static class UserProfilePersistenceMapper
{
    public static UserProfile ToDomain(this UserProfileModel model)
    {
        return UserProfile.Load(
            model.Id,
            model.UserId,
            model.DisplayName,
            model.Bio,
            model.Location,
            model.Gender,
            model.DateOfBirth,
            model.PhoneNumber);
    }

    public static UserProfileModel ToPersistence(this UserProfile domain)
    {
        return new UserProfileModel
        {
            Id = domain.Id,
            UserId = domain.UserId,
            DisplayName = domain.DisplayName,
            Bio = domain.Bio,
            Location = domain.Location,
            Gender = domain.Gender,
            DateOfBirth = domain.DateOfBirth,
            PhoneNumber = domain.PhoneNumber
        };
    }

    public static void ApplyDomainState(this UserProfileModel model, UserProfile domain)
    {
        model.DisplayName = domain.DisplayName;
        model.Bio = domain.Bio;
        model.Location = domain.Location;
        model.Gender = domain.Gender;
        model.DateOfBirth = domain.DateOfBirth;
        model.PhoneNumber = domain.PhoneNumber;
    }
}
