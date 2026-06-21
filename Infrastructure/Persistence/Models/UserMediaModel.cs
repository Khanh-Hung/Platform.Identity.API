using Platform.Domain.Common;
using Platform.Identity.API.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Identity.API.Infrastructure.Persistence.Models
{
    [Table("UserMedias")]
    public sealed class UserMediaModel : Entity
    {
        public Guid UserId { get; set; }
        public UserModel User { get; set; } = null!;
        public UserMediaType Type { get; set; }
        public string BlobName { get; set; } = null!;
        public string ContainerName { get; set; } = null!;
        public string FileName { get; set; } = null!;
        public string ContentType { get; set; } = null!;
        public long Size { get; set; }
        public string AltText { get; set; } = null!;
        public string? Url { get; set; }
        public string? OriginalBlobName { get; set; }
        public string? OriginalUrl { get; set; }
        public double? CropZoom { get; set; }
        public double? CropX { get; set; }
        public double? CropY { get; set; }
    }
}
