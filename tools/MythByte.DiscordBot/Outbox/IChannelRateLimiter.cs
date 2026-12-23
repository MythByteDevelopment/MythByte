namespace MythByte.DiscordBot.Outbox;

public interface IChannelRateLimiter
{
    int Available(string channelId);
    void Record(string channelId);
    void Pause(string channelId, TimeSpan duration);
}
