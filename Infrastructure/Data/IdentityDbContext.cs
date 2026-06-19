using Microsoft.EntityFrameworkCore;
using Platform.BuildingBlocks.Abstractions;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.Infrastructure.Data;

namespace Platform.Identity.API.Infrastructure.Data
{
    public class IdentityDbContext : BaseDbContext
    {
        public IdentityDbContext(DbContextOptions<IdentityDbContext> options, ICurrentUserProvider? currentUserProvider = null) : base(options, currentUserProvider)
        {
        }
        public DbSet<UserModel> Users { get; set; }
        public DbSet<UserProfileModel> UserProfiles { get; set; }
        public DbSet<UserMediaModel> UserMedias { get; set; }
        public DbSet<InboxMessageModel> InboxMessages { get; set; }
        public DbSet<KeycloakUserRegisteredRetryMessageModel> KeycloakUserRegisteredRetryMessages { get; set; }
        public DbSet<StoreCreatedRetryMessageModel> StoreCreatedRetryMessages { get; set; }
        public DbSet<OutboxMessageModel> OutboxMessages { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserModel>().HasIndex(u => u.IdentityId).IsUnique();

            modelBuilder.Entity<UserModel>()
                .HasMany(x => x.Medias)
                .WithOne(x => x.User)
                .HasForeignKey(x => x.UserId);

            modelBuilder.Entity<UserModel>()
                .HasOne(x => x.Profile)
                .WithOne(x => x.User)
                .HasForeignKey<UserProfileModel>(x => x.UserId);

            modelBuilder.Entity<UserProfileModel>(builder =>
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
            });

            modelBuilder.Entity<UserMediaModel>(builder =>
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

                builder.HasIndex(x => new { x.UserId, x.Type })
                    .IsUnique();
            });
            modelBuilder.Entity<InboxMessageModel>()
                .HasIndex(x => new { x.MessageId, x.ConsumerGroup })
                .IsUnique();
            modelBuilder.Entity<InboxMessageModel>()
                .HasIndex(x => x.ProcessedAt);
            modelBuilder.Entity<KeycloakUserRegisteredRetryMessageModel>()
                .HasIndex(x => x.NextAttemptAt);
            modelBuilder.Entity<KeycloakUserRegisteredRetryMessageModel>()
                .HasIndex(x => new { x.MessageId, x.ConsumerGroup })
                .IsUnique();
            modelBuilder.Entity<StoreCreatedRetryMessageModel>()
                .HasIndex(x => x.NextAttemptAt);
            modelBuilder.Entity<StoreCreatedRetryMessageModel>()
                .HasIndex(x => new { x.MessageId, x.ConsumerGroup })
                .IsUnique();
            modelBuilder.Entity<OutboxMessageModel>().HasIndex(x => x.ProcessedAt);
            modelBuilder.Entity<OutboxMessageModel>().HasIndex(x => x.NextRetryAt);

            base.OnModelCreating(modelBuilder);
        }
    }
}
