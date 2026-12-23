using System.ComponentModel.DataAnnotations;

namespace MythByte.DiscordBot.Options;

public class DiscordBotOptions
{
    public const string SectionName = "DiscordBot";

    [Required]
    public required string Token { get; init; }

    [Required]
    [RegularExpression("^[0-9]{17,20}$", ErrorMessage = "DiscordBot:GuildId must be a Discord server id.")]
    public required string GuildId { get; init; }

    [Required]
    [Url]
    public required string ApiBaseUrl { get; init; }

    [Range(1, 10)]
    public required int PollSeconds { get; init; }

    [Range(1, 60)]
    public required int PostsPerMinute { get; init; }

    [Range(1, 100)]
    public required int MaxAttempts { get; init; }

    [Range(1, 3600)]
    public required int FirstRetrySeconds { get; init; }

    [Range(1, 86400)]
    public required int MaxRetrySeconds { get; init; }

    [Range(1, 100)]
    public required int RequestTimeoutSeconds { get; init; }

    public Dictionary<string, DiscordChannelOptions> Channels { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
