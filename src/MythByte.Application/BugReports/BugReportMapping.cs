using MythByte.Application.Discord;
using MythByte.Domain.Enums;
using MythByte.Shared.BugReports;

namespace MythByte.Application.BugReports;

public static class BugReportMapping
{
    public const string OpenTag = "Open";

    public static DiscordMessage ToDiscordMessage(this CreateBugReportRequest request, string username) => new()
    {
        Type = DiscordMessageType.BugReport,
        Title = request.Title.Trim(),
        Text = request.Description.Trim(),
        Fields =
        [
            new DiscordField("Username", username.Replace("_", "\\_"), true),
            new DiscordField("Category", $"{request.Category}", true),
            new DiscordField("Version", request.Version, true),
            new DiscordField("Map", request.Map, true),
            new DiscordField("Position", $"{request.PositionX}, {request.PositionY}", true)
        ],
        Image = request.Screenshot,
        ForumTags = [OpenTag]
    };
}
