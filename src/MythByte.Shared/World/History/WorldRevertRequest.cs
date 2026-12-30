namespace MythByte.Shared.World.History;

public class WorldRevertRequest : WorldHistorySelection
{
    public bool IncludeNewer { get; init; }
}
