using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.BugReports;

public static class BugReportRules
{
    public static TextMessage? TitleProblem(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return BugReportMessages.TitleRequired;
        if (title.Length > FieldLimits.BugReportTitleMaxLength)
            return BugReportMessages.TitleLength;

        return null;
    }

    public static TextMessage? DescriptionProblem(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return BugReportMessages.DescriptionRequired;
        if (description.Length > FieldLimits.BugReportDescriptionMaxLength)
            return BugReportMessages.DescriptionLength;

        return null;
    }
}
