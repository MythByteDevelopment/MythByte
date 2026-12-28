using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.BugReports;

public static class BugReportMessages
{
    public static readonly TextMessage TitleRequired = new("bug_report.title_required");
    public static readonly TextMessage TitleLength = TextMessage.With("bug_report.title_length", ("max", FieldLimits.BugReportTitleMaxLength));
    public static readonly TextMessage DescriptionRequired = new("bug_report.description_required");
    public static readonly TextMessage DescriptionLength = TextMessage.With("bug_report.description_length", ("max", FieldLimits.BugReportDescriptionMaxLength));
    public static readonly TextMessage CategoryInvalid = new("bug_report.category_invalid");
    public static readonly TextMessage VersionInvalid = new("bug_report.version_invalid");
    public static readonly TextMessage MapInvalid = new("bug_report.map_invalid");
    public static readonly TextMessage ScreenshotInvalid = new("bug_report.screenshot_invalid");
    public static readonly TextMessage ScreenshotSize = TextMessage.With("bug_report.screenshot_size", ("max", FieldLimits.BugReportScreenshotMaxBytes / 1024));

    public static TextMessage TooSoon(int minutes) => TextMessage.With("bug_report.too_soon", ("minutes", minutes));
}
