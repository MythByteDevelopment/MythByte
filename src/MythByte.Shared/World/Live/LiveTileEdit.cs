namespace MythByte.Shared.World.Live;

public sealed record LiveTileEdit(string Layer, IReadOnlyList<int> Runs, bool IsUndo, int Change = 0)
{
    public const int RunLength = 3;
    public const int Empty = -1;
}
