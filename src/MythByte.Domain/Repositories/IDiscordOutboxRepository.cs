using MythByte.Domain.Entities;

namespace MythByte.Domain.Repositories;

public interface IDiscordOutboxRepository : IRepository<DiscordOutboxMessage>
{
    Task<List<string>> GetDueChannelKeysAsync(DateTime now, CancellationToken cancellationToken = default);
    Task<List<Guid>> GetDueIdsAsync(string channelKey, DateTime now, int count, CancellationToken cancellationToken = default);
    Task SaveAsync(CancellationToken cancellationToken = default);
}
