namespace MythByte.Shared.World.History;

public class WorldChangeSummary
{
    public required Guid Id { get; init; }
    public required DateTime At { get; init; }
    public required WorldChangeType Type { get; init; }
    public string? By { get; init; }
    public List<WorldChangePart> Parts { get; init; } = [];
}
