using Microsoft.Extensions.Options;
using MythByte.DiscordBot.Options;

namespace MythByte.DiscordBot.Outbox;

public class ChannelRateLimiter(IOptions<DiscordBotOptions> options, TimeProvider timeProvider) : IChannelRateLimiter
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly Dictionary<string, Queue<DateTimeOffset>> _posts = [];
    private readonly Dictionary<string, DateTimeOffset> _pausedUntil = [];

    public int Available(string channelId)
    {
        var now = timeProvider.GetUtcNow();

        if (_pausedUntil.TryGetValue(channelId, out var until) && until > now)
            return 0;
        if (!_posts.TryGetValue(channelId, out var posts))
            return options.Value.PostsPerMinute;

        while (posts.TryPeek(out var oldest) && oldest <= now - Window)
            posts.Dequeue();

        return Math.Max(0, options.Value.PostsPerMinute - posts.Count);
    }

    public void Record(string channelId)
    {
        if (!_posts.TryGetValue(channelId, out var posts))
            _posts[channelId] = posts = new Queue<DateTimeOffset>();

        posts.Enqueue(timeProvider.GetUtcNow());
    }

    public void Pause(string channelId, TimeSpan duration) => _pausedUntil[channelId] = timeProvider.GetUtcNow() + duration;
}
