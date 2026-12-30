namespace MythByte.Shared.World.Backups;

public class WorldBackupDocumentSummary
{
    public required Guid Id { get; init; }
    public required WorldDocumentType Type { get; init; }
    public required string Name { get; init; }
    public required int Version { get; init; }
}
