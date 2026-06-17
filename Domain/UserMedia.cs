using Platform.Identity.API.Domain.Enums;
using Platform.Domain.Common;

namespace Platform.Identity.API.Domain
{
    public sealed class UserMedia : Entity
    {
        public Guid UserId { get; private set; }
        public UserMediaType Type { get; private set; }
        public string BlobName { get; private set; } = null!;
        public string ContainerName { get; private set; } = null!;
        public string FileName { get; private set; } = null!;
        public string ContentType { get; private set; } = null!;
        public long Size { get; private set; }
        public string AltText { get; private set; } = null!;
        public string? Url { get; private set; }

        private UserMedia()
        {
        }

        public UserMedia(
            Guid userId,
            UserMediaType type,
            string blobName,
            string containerName,
            string fileName,
            string contentType,
            long size,
            string altText,
            string? url = null)
        {
            UserId = userId;
            Type = type;
            UpdateMetadata(blobName, containerName, fileName, contentType, size, altText, url);
        }

        public static UserMedia Load(
            Guid id,
            Guid userId,
            UserMediaType type,
            string blobName,
            string containerName,
            string fileName,
            string contentType,
            long size,
            string altText,
            string? url)
        {
            return new UserMedia(userId, type, blobName, containerName, fileName, contentType, size, altText, url)
            {
                Id = id
            };
        }

        public void UpdateMetadata(
            string blobName,
            string containerName,
            string fileName,
            string contentType,
            long size,
            string altText,
            string? url = null)
        {
            BlobName = blobName.Trim();
            ContainerName = containerName.Trim();
            FileName = fileName.Trim();
            ContentType = contentType.Trim();
            Size = size;
            AltText = altText.Trim();
            Url = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        }
    }
}
