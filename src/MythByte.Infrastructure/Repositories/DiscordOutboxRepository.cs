using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure.Persistence;

namespace MythByte.Infrastructure.Repositories;

public class DiscordOutboxRepository(MythByteDbContext context) : Repository<DiscordOutboxMessage>(context), IDiscordOutboxRepository
{
    public Task<List<string>> GetDueChannelKeysAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        return Due(now).Select(m => m.ChannelKey).Distinct().ToListAsync(cancellationToken);
    }

    public Task<List<Guid>> GetDueIdsAsync(string channelKey, DateTime now, int count, CancellationToken cancellationToken = default)
    {
        return Due(now)
            .Where(m => m.ChannelKey == channelKey)
            .OrderBy(m => m.CreatedAt)
            .Select(m => m.Id)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken = default) => Context.SaveChangesAsync(cancellationToken);

    private IQueryable<DiscordOutboxMessage> Due(DateTime now)
    {
        return Set.Where(m => m.Status == DiscordOutboxStatus.Pending && (m.NextAttemptAt == null || m.NextAttemptAt <= now));
    }
}
