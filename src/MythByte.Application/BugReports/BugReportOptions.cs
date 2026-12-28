using System.ComponentModel.DataAnnotations;

namespace MythByte.Application.BugReports;

public class BugReportOptions
{
    public const string SectionName = "BugReports";

    [Range(1, 1440)]
    public required int MinutesBetweenReports { get; init; }
}
