using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Infrastructure.Persistence.Configurations;

namespace MythByte.Infrastructure.Persistence;

public class MythByteDbContext : DbContext
{
    private readonly TimeProvider _timeProvider;

    public MythByteDbContext(DbContextOptions<MythByteDbContext> options, TimeProvider timeProvider) : base(options)
    {
        _timeProvider = timeProvider;
    }

    protected MythByteDbContext(DbContextOptions options, TimeProvider timeProvider) : base(options)
    {
        _timeProvider = timeProvider;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<DiscordOutboxMessage> DiscordOutbox => Set<DiscordOutboxMessage>();
    public DbSet<WorldDocument> WorldDocuments => Set<WorldDocument>();
    public DbSet<WorldChange> WorldChanges => Set<WorldChange>();
    public DbSet<WorldEdit> WorldEdits => Set<WorldEdit>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>().Configure();
        modelBuilder.Entity<Skill>().Configure();
        modelBuilder.Entity<DiscordOutboxMessage>().Configure();
        modelBuilder.Entity<WorldDocument>().Configure();
        modelBuilder.Entity<WorldChange>().Configure();
        modelBuilder.Entity<WorldEdit>().Configure();

        modelBuilder.ApplySoftDeleteFilters();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampEntities();

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampEntities();

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void StampEntities()
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.CreatedAt == default)
                        entry.Entity.CreatedAt = now;
                    if (entry.Entity.UpdatedAt == default)
                        entry.Entity.UpdatedAt = entry.Entity.CreatedAt;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Property(e => e.CreatedAt).IsModified = false;
                    break;
                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    entry.Entity.DeletedAt = now;
                    entry.Entity.UpdatedAt = now;
                    entry.Property(e => e.CreatedAt).IsModified = false;
                    break;
            }
        }
    }
}
