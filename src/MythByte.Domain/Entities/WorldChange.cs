using MythByte.Domain.Enums;

namespace MythByte.Domain.Entities;

public class WorldChange : Entity
{
    public Guid DocumentId { get; set; }
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public WorldChangeKind Kind { get; set; }
    public int Sequence { get; set; }
}
