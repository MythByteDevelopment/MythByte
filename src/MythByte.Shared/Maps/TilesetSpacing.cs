namespace MythByte.Shared.Maps;

public static class TilesetSpacing
{
    public const int Wide = 1 << 16;

    public static TileMap Spread(TileMap map) => Renumber(map, span => (span + Wide - 1) / Wide * Wide);

    public static TileMap Compact(TileMap map) => Renumber(map, span => span);

    private static TileMap Renumber(TileMap map, Func<int, int> space)
    {
        var used = map.Layers.SelectMany(l => l.Gids)
            .Concat(map.ObjectLayers.SelectMany(l => l.Objects).Select(o => o.Gid))
            .Where(g => g > 0)
            .ToHashSet();
        var targets = new Dictionary<int, int>();
        var tilesets = new Tileset[map.Tilesets.Count];
        var next = 1;

        foreach (var index in Enumerable.Range(0, map.Tilesets.Count).OrderBy(i => map.Tilesets[i].FirstGid))
        {
            var tileset = map.Tilesets[index];
            var ids = used.Where(g => ReferenceEquals(map.OwnerOf(g), tileset)).Select(g => g - tileset.FirstGid).ToList();
            foreach (var id in ids)
                targets[tileset.FirstGid + id] = next + id;

            tilesets[index] = tileset with { FirstGid = next };
            next += space(Math.Max(tileset.NextGid - tileset.FirstGid, ids.DefaultIfEmpty(-1).Max() + 1));
        }

        int Translate(int gid) => targets.GetValueOrDefault(gid, gid);

        return map.With(
            tilesets,
            map.Layers.Select(l => l.WithGids(l.Gids.Select(Translate).ToArray())).ToList(),
            map.ObjectLayers.Select(l => new ObjectLayer(l.Name, l.Objects.Select(o => o with { Gid = Translate(o.Gid) }).ToList())).ToList(),
            map.Properties);
    }
}
