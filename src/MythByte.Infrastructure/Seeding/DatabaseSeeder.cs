using Microsoft.EntityFrameworkCore;

namespace MythByte.Infrastructure.Seeding;

public static class DatabaseSeeder
{
    public static void Seed(DbContext context)
    {
        context.SeedUsers();
    }

    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        await context.SeedUsersAsync(cancellationToken);
    }
}
