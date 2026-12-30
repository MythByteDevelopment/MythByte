using MythByte.Domain.Enums;

namespace MythByte.Domain.Entities;

public class WorldEdit
{
    public long Id { get; set; }
    public Guid ChangeId { get; set; }
    public WorldChange? Change { get; set; }
    public Guid DocumentId { get; set; }
    public int Sequence { get; set; }
    public WorldEditKind Kind { get; set; }
    public required string Name { get; set; }
    public int Number { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Length { get; set; }
    public int? FromX { get; set; }
    public int? FromY { get; set; }
    public string? Before { get; set; }
    public string? After { get; set; }
}
