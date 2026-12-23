namespace MythByte.DiscordBot.Outbox;

public interface IOutboxPoster
{
    Task PostDueAsync(CancellationToken cancellationToken);
}
