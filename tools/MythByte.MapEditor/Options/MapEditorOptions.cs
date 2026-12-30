using System.ComponentModel.DataAnnotations;

namespace MythByte.MapEditor.Options;

public class MapEditorOptions
{
    public const string SectionName = "MapEditor";

    [Range(1440, 7680)]
    public required int WindowWidth { get; init; }

    [Range(720, 4320)]
    public required int WindowHeight { get; init; }

    [Required]
    public required string ContentDirectory { get; init; }

    [Required]
    public required string StampsDirectory { get; init; }

    [Required]
    [Url]
    public required string ApiBaseUrl { get; init; }

    [Range(1, 300)]
    public required int ApiTimeoutSeconds { get; init; }

    public string DraftsDirectory { get; init; } = string.Empty;

    public string DownloadsDirectory { get; init; } = string.Empty;

    [Required]
    [Url]
    public required string ReleasesUrl { get; init; }

    [Required]
    [RegularExpression("^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$")]
    public required string Repository { get; init; }

    [Range(10, 10000)]
    public required int UndoSteps { get; init; }
}
