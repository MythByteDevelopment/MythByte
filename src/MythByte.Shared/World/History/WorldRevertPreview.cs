using MythByte.Shared.World.Live;

namespace MythByte.Shared.World.History;

public class WorldRevertPreview
{
    public required LiveBatch Edits { get; init; }
    public int Newer { get; init; }
    public List<string> NewerBy { get; init; } = [];
}
