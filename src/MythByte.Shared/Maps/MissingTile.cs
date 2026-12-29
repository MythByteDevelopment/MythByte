namespace MythByte.Shared.Maps;

public sealed record MissingTile(string Tileset, string TileName, string Layer, int X, int Y)
{
    public override string ToString() => $"tileset '{Tileset}', tile '{TileName}', layer '{Layer}' at ({X}, {Y})";

    public static IReadOnlyList<MissingTile> FindIn(TileMap map)
    {
        if (map.Tilesets.All(t => t.MissingNames is not { Count: > 0 }))
            return [];

        var names = map.Tilesets
            .Where(t => t.MissingNames is not null)
            .SelectMany(t => t.MissingNames!.Select(n => (Gid: t.FirstGid + n.Key, Tileset: t.Name, Name: n.Value)))
            .ToDictionary(n => n.Gid, n => (n.Tileset, n.Name));
        var missing = new List<MissingTile>();
        foreach (var layer in map.Layers)
        {
            for (var i = 0; i < layer.Gids.Length; i++)
            {
                if (names.TryGetValue(layer.Gids[i], out var tile))
                    missing.Add(new MissingTile(tile.Tileset, tile.Name, layer.Name, i % layer.Width, i / layer.Width));
            }
        }

        foreach (var layer in map.ObjectLayers)
        {
            foreach (var mapObject in layer.Objects)
            {
                if (names.TryGetValue(mapObject.Gid, out var tile))
                    missing.Add(new MissingTile(tile.Tileset, tile.Name, layer.Name, (int)(mapObject.X / map.TileWidth), (int)(mapObject.Y / map.TileHeight)));
            }
        }

        return missing;
    }
}
