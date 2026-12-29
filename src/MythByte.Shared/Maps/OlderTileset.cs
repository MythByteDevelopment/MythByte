using System.Globalization;

namespace MythByte.Shared.Maps;

public sealed record OlderTileset(string Name, int TileCount, int MapTileCount)
{
    public const string PropertyPrefix = "tileCount:";

    public static IReadOnlyList<OlderTileset> FindIn(TileMap map) =>
        map.Tilesets
            .Select(t => new OlderTileset(t.Name, t.TileCount, StoredCount(map, t)))
            .Where(t => t.MapTileCount > t.TileCount)
            .ToList();

    internal static Dictionary<string, string> CountProperties(TileMap map)
    {
        var properties = map.Properties
            .Where(p => !p.Key.StartsWith(PropertyPrefix, StringComparison.Ordinal))
            .ToDictionary(p => p.Key, p => p.Value);

        foreach (var tileset in map.Tilesets)
        {
            var count = tileset.MissingNames is { Count: > 0 } ? Math.Max(tileset.TileCount, StoredCount(map, tileset)) : tileset.TileCount;
            properties[PropertyPrefix + tileset.Name] = count.ToString(CultureInfo.InvariantCulture);
        }

        return properties;
    }

    private static int StoredCount(TileMap map, Tileset tileset) =>
        map.Properties.TryGetValue(PropertyPrefix + tileset.Name, out var value) && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var count) ? count : 0;
}
