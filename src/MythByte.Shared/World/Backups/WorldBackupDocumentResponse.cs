namespace MythByte.Shared.World.Backups;

public class WorldBackupDocumentResponse : WorldBackupDocumentSummary
{
    public required string Content { get; init; }
}
