using Microsoft.Extensions.Options;
using MythByte.DiscordBot.Options;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.UnitTests.DiscordBot;

public static class BotSamples
{
    public const string TextChannelId = "100000000000000001";
    public const string ForumChannelId = "100000000000000002";
    public const string GuildId = "100000000000000009";

    public static IOptions<DiscordBotOptions> Options(int postsPerMinute = 5, int maxAttempts = 3) => Microsoft.Extensions.Options.Options.Create(new DiscordBotOptions
    {
        Token = "test-token",
        GuildId = GuildId,
        ApiBaseUrl = "https://discord.test/api/v10/",
        PollSeconds = 5,
        PostsPerMinute = postsPerMinute,
        MaxAttempts = maxAttempts,
        FirstRetrySeconds = 10,
        MaxRetrySeconds = 3600,
        RequestTimeoutSeconds = 15,
        Channels = new Dictionary<string, DiscordChannelOptions>
        {
            ["RareSpawn"] = new() { Enabled = true, ChannelId = TextChannelId },
            ["BugReport"] = new() { Enabled = true, ChannelId = ForumChannelId, IsForum = true },
            ["Release"] = new() { Enabled = false, ChannelId = TextChannelId }
        }
    });

    public static DiscordOutboxMessage Message(DiscordMessageType type = DiscordMessageType.RareSpawn) => new()
    {
        Id = Guid.NewGuid(),
        Type = type,
        ChannelKey = type.ToString(),
        Title = "Rare companion",
        Text = "A Mossling appeared.",
        CreatedAt = new DateTime(2026, 12, 23, 11, 59, 0, DateTimeKind.Utc)
    };
}
