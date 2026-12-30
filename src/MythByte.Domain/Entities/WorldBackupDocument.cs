using MythByte.Domain.Enums;

namespace MythByte.Domain.Entities;

public class WorldBackupDocument : Entity
{
    public Guid BackupId { get; set; }
    public Guid DocumentId { get; set; }
    public WorldDocumentKind Kind { get; set; }
    public required string Name { get; set; }
    public required string Content { get; set; }
    public int Version { get; set; }
}
