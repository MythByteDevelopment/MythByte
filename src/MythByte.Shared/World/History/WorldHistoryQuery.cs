namespace MythByte.Shared.World.History;

public class WorldHistoryQuery : WorldHistorySelection
{
    public const int PageSize = 50;

    public int Skip { get; init; }
}
