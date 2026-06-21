using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Infrastructure.Persistence.Configurations
{
    public sealed class UserMediaConfiguration : IEntityTypeConfiguration<UserMediaModel>
    {
        public void Configure(EntityTypeBuilder<UserMediaModel> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.BlobName)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.ContainerName)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(x => x.FileName)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.ContentType)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.Size)
                .IsRequired();

            builder.Property(x => x.AltText)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(x => x.Url)
                .HasMaxLength(2000);

            builder.Property(x => x.OriginalBlobName)
                .HasMaxLength(255);

            builder.Property(x => x.OriginalUrl)
                .HasMaxLength(2000);

            builder.HasIndex(x => new { x.UserId, x.Type })
                .IsUnique();
        }
    }
}
