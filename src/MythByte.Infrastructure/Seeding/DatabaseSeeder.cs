using Microsoft.EntityFrameworkCore;

namespace MythByte.Infrastructure.Seeding;

public static class DatabaseSeeder
{
    public static void Seed(DbContext context)
    {
    }

    public static Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
