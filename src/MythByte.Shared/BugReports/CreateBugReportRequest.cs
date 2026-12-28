namespace MythByte.Shared.BugReports;

public class CreateBugReportRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public BugReportCategory? Category { get; init; }
    public string Version { get; init; } = string.Empty;
    public string Map { get; init; } = string.Empty;
    public int PositionX { get; init; }
    public int PositionY { get; init; }
    public byte[]? Screenshot { get; init; }
}
