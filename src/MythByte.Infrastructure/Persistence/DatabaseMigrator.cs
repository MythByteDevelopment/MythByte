using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MythByte.Infrastructure.ContentLoading;
using MythByte.Infrastructure.Options;
using MythByte.Infrastructure.Seeding;

namespace MythByte.Infrastructure.Persistence;

public static class DatabaseMigrator
{
    public static void MigrateDatabase(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        if (!options.MigrateOnStartup)
            return;

        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();
        context.Database.Migrate();
        context.SyncContent(scope.ServiceProvider.GetRequiredService<GameContent>());
    }
}
