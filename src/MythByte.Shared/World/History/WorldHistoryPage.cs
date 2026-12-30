namespace MythByte.Shared.World.History;

public class WorldHistoryPage
{
    public required List<WorldChangeSummary> Changes { get; init; }
    public required List<WorldPerson> People { get; init; }
    public required bool HasMore { get; init; }
}
