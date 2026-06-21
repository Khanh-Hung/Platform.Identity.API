using Platform.Identity.API.Domain;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.UserMedias.Mappers;

public static class UserMediaPersistenceMapper
{
    public static UserMedia ToDomain(this UserMediaModel model)
        => UserMedia.Load(
            model.Id,
            model.UserId,
            model.Type,
            model.BlobName,
            model.ContainerName,
            model.FileName,
            model.ContentType,
            model.Size,
            model.AltText,
            model.Url,
            model.OriginalBlobName,
            model.OriginalUrl,
            model.CropZoom,
            model.CropX,
            model.CropY);

    public static UserMediaModel ToPersistence(this UserMedia media)
    {
        return new UserMediaModel
        {
            Id = media.Id,
            UserId = media.UserId,
            Type = media.Type,
            BlobName = media.BlobName,
            ContainerName = media.ContainerName,
            FileName = media.FileName,
            ContentType = media.ContentType,
            Size = media.Size,
            AltText = media.AltText,
            Url = media.Url,
            OriginalBlobName = media.OriginalBlobName,
            OriginalUrl = media.OriginalUrl,
            CropZoom = media.CropZoom,
            CropX = media.CropX,
            CropY = media.CropY
        };
    }

    public static void ApplyDomainState(this UserMediaModel model, UserMedia media)
    {
        model.Type = media.Type;
        model.BlobName = media.BlobName;
        model.ContainerName = media.ContainerName;
        model.FileName = media.FileName;
        model.ContentType = media.ContentType;
        model.Size = media.Size;
        model.AltText = media.AltText;
        model.Url = media.Url;
        model.OriginalBlobName = media.OriginalBlobName;
        model.OriginalUrl = media.OriginalUrl;
        model.CropZoom = media.CropZoom;
        model.CropX = media.CropX;
        model.CropY = media.CropY;
    }
}
