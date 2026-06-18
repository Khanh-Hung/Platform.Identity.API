using Platform.Identity.API.Domain;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.Users.Mappers;

public static class UserPersistenceMapper
{
    public static User ToDomain(this UserModel model)
    {
        return User.Load(
            model.Id,
            model.IdentityId,
            model.UserName,
            model.Email,
            model.FirstName,
            model.LastName,
            model.Bio);
    }

    public static UserModel ToPersistence(this User domain)
    {
        return new UserModel(domain.Id)
        {
            IdentityId = domain.IdentityId,
            UserName = domain.UserName,
            Email = domain.Email,
            FirstName = domain.FirstName,
            LastName = domain.LastName,
            Bio = domain.Bio
        };
    }

    public static void ApplyIdentityState(this UserModel model, User domain)
    {
        model.UserName = domain.UserName;
        model.Email = domain.Email;
        model.FirstName = domain.FirstName;
        model.LastName = domain.LastName;
    }

    public static void ApplyProfileState(this UserModel model, User domain)
    {
        model.Bio = domain.Bio;
    }
}
