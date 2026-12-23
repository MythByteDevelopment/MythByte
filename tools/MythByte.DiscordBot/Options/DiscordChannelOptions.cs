namespace MythByte.DiscordBot.Options;

public class DiscordChannelOptions
{
    public bool Enabled { get; init; }

    public string? ChannelId { get; init; }

    public bool IsForum { get; init; }
}
