namespace MythByte.Shared.World.Backups;

public class WorldBackupResponse : WorldBackupSummary
{
    public required List<WorldBackupDocumentSummary> Documents { get; init; }
}
