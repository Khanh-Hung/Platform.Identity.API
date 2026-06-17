using Platform.Identity.API.Domain;
using Platform.Identity.API.Domain.Enums;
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
            model.Bio,
            model.Medias.FirstOrDefault(x => x.Type == UserMediaType.Avatar)?.Url);
    }

    public static UserModel ToPersistence(this User domain)
    {
        return new UserModel(domain.Id)
        {
            IdentityId = domain.IdentityId,
            UserName = domain.UserName,
            Email = domain.Email,
            Bio = domain.Bio
        };
    }

    public static void UpdateIdentity(this UserModel model, User domain)
    {
        model.UserName = domain.UserName;
        model.Email = domain.Email;
    }

    public static void UpdateProfile(this UserModel model, User domain)
    {
        model.Bio = domain.Bio;
    }
}
