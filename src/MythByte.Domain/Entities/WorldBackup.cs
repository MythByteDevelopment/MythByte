using MythByte.Domain.Enums;

namespace MythByte.Domain.Entities;

public class WorldBackup : Entity
{
    public WorldBackupReason Reason { get; set; }
    public string? Name { get; set; }
    public Guid? CreatorId { get; set; }
    public User? Creator { get; set; }
    public List<WorldBackupDocument> Documents { get; set; } = [];
}
