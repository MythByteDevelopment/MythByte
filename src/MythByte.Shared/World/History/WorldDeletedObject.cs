namespace MythByte.Shared.World.History;

public class WorldDeletedObject
{
    public required int ObjectId { get; init; }
    public required Guid ChangeId { get; init; }
    public required string Description { get; init; }
    public required DateTime At { get; init; }
    public string? By { get; init; }
}
