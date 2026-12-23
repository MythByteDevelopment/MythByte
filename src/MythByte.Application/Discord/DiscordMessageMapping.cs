using MythByte.Domain.Entities;

namespace MythByte.Application.Discord;

public static class DiscordMessageMapping
{
    public const string HiddenPlayerName = "A player";

    public static DiscordMessage WithPlayerName(this DiscordMessage message)
    {
        if (message.Player is null)
            return message;

        var name = message.Player.IsProfilePublic ? message.Player.Name : HiddenPlayerName;

        return message with
        {
            Title = message.Title.Replace(DiscordMessage.PlayerPlaceholder, name),
            Text = message.Text.Replace(DiscordMessage.PlayerPlaceholder, name),
            Fields = [.. message.Fields.Select(f => f with { Value = f.Value.Replace(DiscordMessage.PlayerPlaceholder, name) })]
        };
    }

    public static DiscordOutboxMessage ToOutboxMessage(this DiscordMessage message) => new()
    {
        Type = message.Type,
        ChannelKey = message.ChannelKey ?? message.Type.ToString(),
        Title = message.Title,
        Text = message.Text,
        Fields = [.. message.Fields.Select(f => new DiscordOutboxField { Name = f.Name, Value = f.Value, Inline = f.Inline })],
        Image = message.Image,
        ForumTags = [.. message.ForumTags]
    };
}
