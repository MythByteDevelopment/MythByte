using Microsoft.EntityFrameworkCore;
using MythByte.Infrastructure.ContentLoading;

namespace MythByte.Infrastructure.Seeding;

public static class ContentSeeder
{
    public static int SyncContent(this DbContext context, GameContent content)
    {
        var strategy = context.Database.CreateExecutionStrategy();

        return strategy.Execute(() =>
        {
            context.ChangeTracker.Clear();
            using var transaction = context.Database.BeginTransaction();

            context.SyncSkills(content.Skills);
            var changes = context.SaveChanges();

            transaction.Commit();

            return changes;
        });
    }
}
