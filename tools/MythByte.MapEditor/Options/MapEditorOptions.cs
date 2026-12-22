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

    [Range(10, 10000)]
    public required int UndoSteps { get; init; }
}
