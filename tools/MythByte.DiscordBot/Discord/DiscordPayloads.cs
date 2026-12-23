using MythByte.Application.Discord;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.DiscordBot.Discord;

public static class DiscordPayloads
{
    private const int ThreadNameMaxLength = 100;

    public static string Reference(this DiscordOutboxMessage message) => $"MythByte #{message.Id.ToString("N")[..8]}";

    public static string ThreadName(this DiscordOutboxMessage message)
    {
        var title = message.Title.Trim();

        return title.Length > ThreadNameMaxLength ? title[..(ThreadNameMaxLength - 3)].TrimEnd() + "..." : title;
    }

    public static DiscordMessagePayload ToPayload(this DiscordOutboxMessage message)
    {
        var fileName = message.Image is null ? null : DiscordImages.FileNameOf(message.Image);

        var embed = new DiscordEmbed(
            message.Title,
            message.Text,
            ColorOf(message.Type),
            message.CreatedAt,
            [.. message.Fields.Select(f => new DiscordEmbedField(f.Name, f.Value, f.Inline))],
            new DiscordEmbedFooter(message.Reference()),
            fileName is null ? null : new DiscordEmbedImage($"attachment://{fileName}"));

        return new DiscordMessagePayload(
            [embed],
            new DiscordAllowedMentions([]),
            fileName is null ? null : [new DiscordAttachment(0, fileName)]);
    }

    private static int ColorOf(DiscordMessageType type) => type switch
    {
        DiscordMessageType.BugReport => 0x8C4A3C,
        DiscordMessageType.ServerAlert => 0xA83232,
        DiscordMessageType.RareSpawn => 0x5E7A4A,
        DiscordMessageType.WorldBoss => 0x6B4A6E,
        DiscordMessageType.GameEvent => 0x4A6A85,
        DiscordMessageType.TournamentResult => 0xB08D45,
        DiscordMessageType.Release => 0x6B6A64,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };
}
