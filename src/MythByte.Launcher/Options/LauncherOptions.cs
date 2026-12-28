using System.ComponentModel.DataAnnotations;

namespace MythByte.Launcher.Options;

public class LauncherOptions
{
    public const string SectionName = "Launcher";

    [Range(320, 7680)]
    public required int WindowWidth { get; init; }

    [Range(180, 4320)]
    public required int WindowHeight { get; init; }

    [Required]
    [Url]
    public required string ApiBaseUrl { get; init; }

    [Required]
    [RegularExpression("^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$")]
    public required string Repository { get; init; }

    public string InstallDirectory { get; init; } = string.Empty;

    [Range(1, 120)]
    public required int RequestTimeoutSeconds { get; init; }

    [Range(1, 300)]
    public required int StallTimeoutSeconds { get; init; }

    [Range(0, 60)]
    public required int StartCheckSeconds { get; init; }

    [Range(1, 120)]
    public required int ClientExitTimeoutSeconds { get; init; }
}
