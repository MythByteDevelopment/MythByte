using MythByte.Shared.BugReports;

namespace MythByte.UnitTests.Application;

public static class BugReportSamples
{
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

    public static CreateBugReportRequest Request(
        string title = "Stuck in a wall",
        string description = "I walked into the wall next to the pond.",
        BugReportCategory? category = BugReportCategory.Gameplay,
        string version = "1.2.3",
        string map = "start",
        byte[]? screenshot = null) => new()
        {
            Title = title,
            Description = description,
            Category = category,
            Version = version,
            Map = map,
            PositionX = 12,
            PositionY = 8,
            Screenshot = screenshot
        };
}
