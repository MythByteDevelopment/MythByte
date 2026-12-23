using MythByte.Domain.Enums;

namespace MythByte.Application.Discord;

public record DiscordMessage
{
    public const string PlayerPlaceholder = "{player}";

    public required DiscordMessageType Type { get; init; }
    public required string Title { get; init; }
    public required string Text { get; init; }
    public string? ChannelKey { get; init; }
    public DiscordPlayer? Player { get; init; }
    public IReadOnlyList<DiscordField> Fields { get; init; } = [];
    public byte[]? Image { get; init; }
    public IReadOnlyList<string> ForumTags { get; init; } = [];
}

public record DiscordField(string Name, string Value, bool Inline = false);

public record DiscordPlayer(string Name, bool IsProfilePublic);
