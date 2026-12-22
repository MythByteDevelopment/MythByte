namespace MythByte.Shared.Maps;

public sealed record Tileset(
    int FirstGid,
    string Name,
    int TileWidth,
    int TileHeight,
    int TileCount,
    int Columns,
    string ImagePath,
    IReadOnlyDictionary<int, string>? TileNames = null,
    string? SourcePath = null,
    IReadOnlyDictionary<int, string>? MissingNames = null)
{
    public int NextGid => FirstGid + Math.Max(TileCount, (MissingNames?.Keys.DefaultIfEmpty(-1).Max() ?? -1) + 1);

    public bool Contains(int gid) => gid >= FirstGid && gid < FirstGid + TileCount;

    public (int X, int Y) SourceOf(int gid)
    {
        var localId = gid - FirstGid;
        return (localId % Columns * TileWidth, localId / Columns * TileHeight);
    }
}
