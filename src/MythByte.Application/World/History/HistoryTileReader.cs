namespace MythByte.Application.World.History;

public sealed class HistoryTileReader(Func<uint, HistoryTile?> read)
{
    private readonly Dictionary<uint, HistoryTile?> _known = [];

    public HistoryTile? Read(uint gid)
    {
        if (gid == 0)
            return null;

        if (!_known.TryGetValue(gid, out var tile))
            _known[gid] = tile = read(gid);

        return tile;
    }
}
