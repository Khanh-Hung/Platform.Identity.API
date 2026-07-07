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
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);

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

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<Enum>()
                .HaveConversion<string>();
        }
    }
}
