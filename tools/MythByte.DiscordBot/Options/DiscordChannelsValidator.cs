using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace MythByte.DiscordBot.Options;

public partial class DiscordChannelsValidator : IValidateOptions<DiscordBotOptions>
{
    public ValidateOptionsResult Validate(string? name, DiscordBotOptions options)
    {
        var problems = options.Channels
            .Where(c => c.Value.Enabled && !ChannelId().IsMatch(c.Value.ChannelId ?? string.Empty))
            .Select(c => $"{DiscordBotOptions.SectionName}:Channels:{c.Key} is enabled but ChannelId is not a Discord channel id.")
            .ToList();

        return problems.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problems);
    }

    [GeneratedRegex("^[0-9]{17,20}$")]
    private static partial Regex ChannelId();
}
