using System.ComponentModel.DataAnnotations;

namespace MythByte.Application.World.Live;

public class LiveEditingOptions
{
    public const string SectionName = "LiveEditing";

    [Range(1, 60)]
    public required int SaveSeconds { get; init; }

    [Range(1, 1440)]
    public required int KeepMinutes { get; init; }
}
