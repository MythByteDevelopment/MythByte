using System.ComponentModel.DataAnnotations;

namespace MythByte.Application.World.Backups;

public class WorldBackupOptions
{
    public const string SectionName = "WorldBackups";

    [Range(0, 23)]
    public required int DailyHour { get; init; }

    [Range(0, 3650)]
    public required int KeepAutomaticDays { get; init; }

    [Range(0, 3650)]
    public required int KeepNamedDays { get; init; }
}
