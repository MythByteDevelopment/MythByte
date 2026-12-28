using MythByte.Application.Discord;
using MythByte.Shared.BugReports;
using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Application.BugReports;

public static class BugReportValidation
{
    public static void Validate(this CreateBugReportRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problem = BugReportRules.TitleProblem(request.Title) ?? BugReportRules.DescriptionProblem(request.Description);
        if (problem is not null)
            throw TextErrors.Invalid(problem);

        if (request.Category is not { } category || !Enum.IsDefined(category))
            throw TextErrors.Invalid(BugReportMessages.CategoryInvalid);
        if (string.IsNullOrWhiteSpace(request.Version) || request.Version.Length > FieldLimits.BugReportVersionMaxLength)
            throw TextErrors.Invalid(BugReportMessages.VersionInvalid);
        if (string.IsNullOrWhiteSpace(request.Map) || request.Map.Length > FieldLimits.BugReportMapMaxLength)
            throw TextErrors.Invalid(BugReportMessages.MapInvalid);

        if (request.Screenshot is null)
            return;
        if (request.Screenshot.Length > FieldLimits.BugReportScreenshotMaxBytes)
            throw TextErrors.Invalid(BugReportMessages.ScreenshotSize);
        if (DiscordImages.FileNameOf(request.Screenshot) is null)
            throw TextErrors.Invalid(BugReportMessages.ScreenshotInvalid);
    }
}
