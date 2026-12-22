namespace MythByte.Shared.Maps;

internal static class TileRemapper
{
    public static (List<Tileset> Tilesets, List<TileLayer> Layers, List<ObjectLayer> ObjectLayers) Remap(
        List<Tileset> tilesets,
        List<TileLayer> layers,
        List<ObjectLayer> objectLayers,
        IReadOnlyDictionary<string, string> properties,
        string path)
    {
        var usedGids = layers
            .SelectMany(l => l.Gids)
            .Concat(objectLayers.SelectMany(l => l.Objects).Select(o => o.Gid))
            .Where(g => g > 0)
            .ToHashSet();
        var usedIds = tilesets.Select(_ => new List<int>()).ToList();

        foreach (var gid in usedGids)
        {
            if (OwnerOf(gid, tilesets) is { } owner)
                usedIds[tilesets.IndexOf(owner)].Add(gid - owner.FirstGid);
        }

        var targets = new Dictionary<int, (int TilesetIndex, int LocalId)>();
        var updated = new List<Tileset>();
        var spans = new List<int>();

        for (var index = 0; index < tilesets.Count; index++)
        {
            var tileset = tilesets[index];
            var stored = StoredNames(tileset, properties, path);
            var current = TileNames.ByName(tileset.TileNames);
            var missing = new Dictionary<string, int>(StringComparer.Ordinal);
            var used = usedIds[index];
            var firstFree = Math.Max(tileset.TileCount, used.Where(id => !stored.ContainsKey(id)).DefaultIfEmpty(-1).Max() + 1);

            foreach (var id in used.Order())
            {
                var target = id;
                if (stored.TryGetValue(id, out var name) && tileset.TileNames?.GetValueOrDefault(id) != name
                    && !current.TryGetValue(name, out target)
                    && !missing.TryGetValue(name, out target))
                {
                    target = firstFree + missing.Count;
                    missing[name] = target;
                }

                targets[tileset.FirstGid + id] = (index, target);
            }

            updated.Add(tileset with { MissingNames = missing.Count == 0 ? null : missing.ToDictionary(m => m.Value, m => m.Key) });
            spans.Add(missing.Count == 0 ? firstFree : firstFree + missing.Count);
        }

        AssignFirstGids(updated, spans);

        int Translate(int gid) => targets.TryGetValue(gid, out var target) ? updated[target.TilesetIndex].FirstGid + target.LocalId : gid;

        return (
            updated,
            layers.Select(l => l.WithGids(l.Gids.Select(Translate).ToArray())).ToList(),
            objectLayers.Select(l => new ObjectLayer(l.Name, l.Objects.Select(o => o with { Gid = Translate(o.Gid) }).ToList())).ToList());
    }

    private static void AssignFirstGids(List<Tileset> tilesets, List<int> spans)
    {
        var order = Enumerable.Range(0, tilesets.Count).OrderBy(i => tilesets[i].FirstGid).ToList();
        var overlaps = order.Zip(order.Skip(1)).Any(p => tilesets[p.First].FirstGid + spans[p.First] > tilesets[p.Second].FirstGid);
        if (!overlaps)
            return;

        var next = 1;
        foreach (var index in order)
        {
            tilesets[index] = tilesets[index] with { FirstGid = next };
            next += spans[index];
        }
    }

    private static Dictionary<int, string> StoredNames(Tileset tileset, IReadOnlyDictionary<string, string> properties, string path)
    {
        if (!properties.TryGetValue(TileNames.PropertyName(tileset.Name), out var value))
            return [];

        try
        {
            return TileNames.Parse(value);
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException($"Map '{path}' has an invalid '{TileNames.PropertyName(tileset.Name)}' property: {exception.Message}", exception);
        }
    }

    private static Tileset? OwnerOf(int gid, List<Tileset> tilesets) => tilesets.Where(t => t.FirstGid <= gid).MaxBy(t => t.FirstGid);
}
