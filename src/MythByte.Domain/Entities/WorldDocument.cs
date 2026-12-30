using MythByte.Domain.Enums;

namespace MythByte.Domain.Entities;

public class WorldDocument : Entity
{
    public WorldDocumentKind Kind { get; set; }
    public required string Name { get; set; }
    public required string Content { get; set; }
    public int Version { get; set; } = 1;
    public Guid? EditorId { get; set; }
    public User? Editor { get; set; }
}
