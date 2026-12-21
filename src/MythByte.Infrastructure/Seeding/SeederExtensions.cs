using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;

namespace MythByte.Infrastructure.Seeding;

public static class SeederExtensions
{
    public static bool SeedIfEmpty<T>(this DbContext context, Func<IEnumerable<T>> rows) where T : Entity
    {
        var set = context.Set<T>();

        if (set.IgnoreQueryFilters().Any())
            return false;

        set.AddRange(rows());
        context.SaveChanges();

        return true;
    }

    public static async Task<bool> SeedIfEmptyAsync<T>(this DbContext context, Func<IEnumerable<T>> rows, CancellationToken cancellationToken = default) where T : Entity
    {
        var set = context.Set<T>();

        if (await set.IgnoreQueryFilters().AnyAsync(cancellationToken))
            return false;

        set.AddRange(rows());
        await context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
