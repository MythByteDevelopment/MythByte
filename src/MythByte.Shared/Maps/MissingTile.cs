namespace MythByte.Shared.Maps;

public sealed record MissingTile(string Tileset, string TileName, string Layer, int X, int Y)
{
    public override string ToString() => $"tileset '{Tileset}', tile '{TileName}', layer '{Layer}' at ({X}, {Y})";

    public static IReadOnlyList<MissingTile> FindIn(TileMap map)
    {
        if (map.Tilesets.All(t => t.MissingNames is not { Count: > 0 }))
            return [];

        var missing = new List<MissingTile>();
        foreach (var layer in map.Layers)
        {
            for (var y = 0; y < layer.Height; y++)
            {
                for (var x = 0; x < layer.Width; x++)
                    AddIfMissing(missing, map, layer.GidAt(x, y), layer.Name, x, y);
            }
        }

        foreach (var layer in map.ObjectLayers)
        {
            foreach (var mapObject in layer.Objects)
                AddIfMissing(missing, map, mapObject.Gid, layer.Name, (int)(mapObject.X / map.TileWidth), (int)(mapObject.Y / map.TileHeight));
        }

        return missing;
    }

    private static void AddIfMissing(List<MissingTile> missing, TileMap map, int gid, string layer, int x, int y)
    {
        if (map.OwnerOf(gid) is { MissingNames: { } names } tileset && names.TryGetValue(gid - tileset.FirstGid, out var name))
            missing.Add(new MissingTile(tileset.Name, name, layer, x, y));
    }
}
