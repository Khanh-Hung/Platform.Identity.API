using Platform.Identity.API.Application.Features.UserMedias.Responses;
using Platform.Identity.API.Domain;
using Platform.Identity.API.Domain.Enums;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.UserMedias.Mappers
{
    public static class UserMediaResponseMapper
    {
        public static UserMediaResponse ToResponse(this UserMediaModel media)
        {
            return new UserMediaResponse
            {
                Type = media.Type.ToString(),
                FileName = media.FileName,
                ContentType = media.ContentType,
                Size = media.Size,
                AltText = media.AltText,
                Url = media.Url
            };
        }

        public static UserMediaResponse ToResponse(this UserMedia media)
        {
            return new UserMediaResponse
            {
                Type = media.Type.ToString(),
                FileName = media.FileName,
                ContentType = media.ContentType,
                Size = media.Size,
                AltText = media.AltText,
                Url = media.Url
            };
        }

        public static UserMediaResponse? FindResponse(this IEnumerable<UserMediaModel> medias, UserMediaType type)
            => medias.FirstOrDefault(x => x.Type == type)?.ToResponse();
    }
}
