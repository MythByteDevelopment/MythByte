using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MythByte.Infrastructure.Persistence;

namespace MythByte.IntegrationTests.Persistence;

public class TestDbContext(DbContextOptions<TestDbContext> options, TimeProvider timeProvider) : MythByteDbContext(options, timeProvider)
{
    public DbSet<TestEntity> TestEntities => Set<TestEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TestEntity>();

        base.OnModelCreating(modelBuilder);
    }

    public static TestDbContext CreateSqlite(TimeProvider timeProvider)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<TestDbContext>().UseSqlite(connection).Options;
        var context = new TestDbContext(options, timeProvider);
        context.Database.EnsureCreated();

        return context;
    }
}
