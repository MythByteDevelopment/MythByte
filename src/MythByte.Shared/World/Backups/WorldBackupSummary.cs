namespace MythByte.Shared.World.Backups;

public class WorldBackupSummary
{
    public required Guid Id { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required WorldBackupType Reason { get; init; }
    public string? Name { get; init; }
    public string? CreatedBy { get; init; }
    public required int DocumentCount { get; init; }
}
