using MythByte.Shared.Validation;

namespace MythByte.Application.Discord;

public static class DiscordMessageValidation
{
    public static void Validate(this DiscordMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (!Enum.IsDefined(message.Type))
            throw new ArgumentException("Discord message type is unknown.");
        if (message.ChannelKey is not null)
            CheckText("Channel key", message.ChannelKey, FieldLimits.DiscordChannelKeyMaxLength);

        CheckText("Title", message.Title, FieldLimits.DiscordTitleMaxLength);
        CheckText("Text", message.Text, FieldLimits.DiscordTextMaxLength);

        if (message.Fields.Count > FieldLimits.DiscordMaxFields)
            throw new ArgumentException($"A Discord message can have at most {FieldLimits.DiscordMaxFields} fields.");

        foreach (var field in message.Fields)
        {
            CheckText("Field name", field.Name, FieldLimits.DiscordFieldNameMaxLength);
            CheckText("Field value", field.Value, FieldLimits.DiscordFieldValueMaxLength);
        }

        var length = message.Title.Length + message.Text.Length + message.Fields.Sum(f => f.Name.Length + f.Value.Length);
        if (length > FieldLimits.DiscordTotalMaxLength)
            throw new ArgumentException($"A Discord message can have at most {FieldLimits.DiscordTotalMaxLength} characters in total.");

        if (message.ForumTags.Count > FieldLimits.DiscordMaxForumTags)
            throw new ArgumentException($"A Discord message can have at most {FieldLimits.DiscordMaxForumTags} forum tags.");
        if (message.ForumTags.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Forum tag is required.");

        if (message.Image is null)
            return;
        if (message.Image.Length > FieldLimits.DiscordImageMaxBytes)
            throw new ArgumentException($"Image can be at most {FieldLimits.DiscordImageMaxBytes / (1024 * 1024)} MB.");
        if (DiscordImages.FileNameOf(message.Image) is null)
            throw new ArgumentException("Image must be a PNG or JPEG.");
    }

    private static void CheckText(string name, string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required.");
        if (value.Length > maxLength)
            throw new ArgumentException($"{name} can be at most {maxLength} characters.");
    }
}
