using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Infrastructure.Persistence.Configurations
{
    public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfileModel>
    {
        public void Configure(EntityTypeBuilder<UserProfileModel> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.DisplayName)
                .HasMaxLength(100);

            builder.Property(x => x.Bio)
                .HasMaxLength(1000);

            builder.Property(x => x.Location)
                .HasMaxLength(200);

            builder.Property(x => x.Gender)
                .HasMaxLength(50);

            builder.Property(x => x.PhoneNumber)
                .HasMaxLength(30);

            builder.HasIndex(x => x.UserId)
                .IsUnique();
        }
    }
}
