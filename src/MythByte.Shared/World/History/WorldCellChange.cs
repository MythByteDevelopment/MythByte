namespace MythByte.Shared.World.History;

public class WorldCellChange
{
    public required Guid ChangeId { get; init; }
    public required DateTime At { get; init; }
    public required WorldChangeType Type { get; init; }
    public string? By { get; init; }
    public string? Layer { get; init; }
    public string? Before { get; init; }
    public string? After { get; init; }
}
