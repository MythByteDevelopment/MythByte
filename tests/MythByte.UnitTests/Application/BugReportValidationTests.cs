using MythByte.Application.BugReports;
using MythByte.Shared.BugReports;
using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.UnitTests.Application;

public class BugReportValidationTests
{
    public static TheoryData<CreateBugReportRequest, string> InvalidRequests => new()
    {
        { BugReportSamples.Request(title: " "), BugReportMessages.TitleRequired.Key },
        { BugReportSamples.Request(title: new string('a', FieldLimits.BugReportTitleMaxLength + 1)), BugReportMessages.TitleLength.Key },
        { BugReportSamples.Request(description: ""), BugReportMessages.DescriptionRequired.Key },
        { BugReportSamples.Request(description: new string('a', FieldLimits.BugReportDescriptionMaxLength + 1)), BugReportMessages.DescriptionLength.Key },
        { BugReportSamples.Request(category: null), BugReportMessages.CategoryInvalid.Key },
        { BugReportSamples.Request(category: (BugReportCategory)99), BugReportMessages.CategoryInvalid.Key },
        { BugReportSamples.Request(version: ""), BugReportMessages.VersionInvalid.Key },
        { BugReportSamples.Request(version: new string('1', FieldLimits.BugReportVersionMaxLength + 1)), BugReportMessages.VersionInvalid.Key },
        { BugReportSamples.Request(map: ""), BugReportMessages.MapInvalid.Key },
        { BugReportSamples.Request(map: new string('a', FieldLimits.BugReportMapMaxLength + 1)), BugReportMessages.MapInvalid.Key },
        { BugReportSamples.Request(screenshot: [1, 2, 3]), BugReportMessages.ScreenshotInvalid.Key },
        { BugReportSamples.Request(screenshot: new byte[FieldLimits.BugReportScreenshotMaxBytes + 1]), BugReportMessages.ScreenshotSize.Key }
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public void Validate_InvalidRequest_ThrowsWithMessage(CreateBugReportRequest request, string messageKey)
    {
        var exception = Assert.Throws<ArgumentException>(request.Validate);

        Assert.Equal(messageKey, TextErrors.TextOf(exception)!.Key);
    }

    [Fact]
    public void Validate_LongestAllowedTexts_DoesNotThrow()
    {
        var request = BugReportSamples.Request(
            title: new string('a', FieldLimits.BugReportTitleMaxLength),
            description: new string('a', FieldLimits.BugReportDescriptionMaxLength),
            screenshot: BugReportSamples.Jpeg);

        request.Validate();
    }

    [Fact]
    public void Validate_NoScreenshot_DoesNotThrow()
    {
        BugReportSamples.Request().Validate();
    }

    [Fact]
    public void RequestLimit_LargestScreenshotAsBase64_FitsWithTexts()
    {
        var screenshot = (FieldLimits.BugReportScreenshotMaxBytes + 2) / 3 * 4;
        var texts = (FieldLimits.BugReportTitleMaxLength + FieldLimits.BugReportDescriptionMaxLength + FieldLimits.BugReportMapMaxLength + FieldLimits.BugReportVersionMaxLength) * 6;

        Assert.True(screenshot + texts + 1024 <= FieldLimits.BugReportRequestMaxBytes);
        Assert.True(FieldLimits.BugReportRequestMaxBytes < 1024 * 1024);
    }
}
