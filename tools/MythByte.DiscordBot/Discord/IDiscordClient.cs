using MythByte.Domain.Entities;

namespace MythByte.DiscordBot.Discord;

public interface IDiscordClient
{
    Task<PostResult> PostAsync(string channelId, bool isForum, DiscordOutboxMessage message, CancellationToken cancellationToken);
    Task<PostResult> FindPostedAsync(string channelId, bool isForum, DiscordOutboxMessage message, CancellationToken cancellationToken);
}
