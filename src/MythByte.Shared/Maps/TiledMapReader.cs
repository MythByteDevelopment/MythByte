using System.Text.Json;
using System.Text.Json.Nodes;

namespace MythByte.Shared.Maps;

public static class TiledMapReader
{
    private const uint GidMask = 0x0FFFFFFF;
    private const string TileLayerType = "tilelayer";
    private const string ObjectLayerType = "objectgroup";
    private const string GroupLayerType = "group";

    public static TileMap Read(string path)
    {
        RequireFile(path);
        var map = ReadMap(path, Deserialize(path, TiledJsonContext.Default.TiledMapJson), null);
        var missing = MissingTile.FindIn(map);

        if (missing.Count > 0)
            throw new InvalidDataException($"Map '{path}' uses tiles whose name no longer exists in their tileset: {string.Join("; ", missing)}.");

        return map;
    }

    public static TiledMapReadResult ReadForEditing(string path)
    {
        RequireFile(path);

        return ParseForEditing(File.ReadAllText(path), path);
    }

    public static TiledMapReadResult ParseForEditing(string json, string path)
    {
        JsonObject source;
        TiledMapJson content;
        try
        {
            source = JsonNode.Parse(json) as JsonObject ?? throw new InvalidDataException($"Map file '{path}' is not a Tiled map.");
            content = JsonSerializer.Deserialize(json, TiledJsonContext.Default.TiledMapJson)!;
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"'{path}' is not valid Tiled JSON: {exception.Message}", exception);
        }

        var map = ReadMap(path, content, source);
        return new TiledMapReadResult(map, MissingTile.FindIn(map));
    }

    private static void RequireFile(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Map file '{path}' does not exist.", path);
    }

    private static TileMap ReadMap(string path, TiledMapJson map, JsonObject? source)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path)) ?? string.Empty;

        if (map.Type != "map")
            throw new InvalidDataException($"Map file '{path}' is not a Tiled map.");

        if (map.Orientation != "orthogonal")
            throw new InvalidDataException($"Map file '{path}' must use orthogonal orientation.");

        if (map.Infinite)
            throw new InvalidDataException($"Map file '{path}' must not be infinite.");

        if (map.Width <= 0 || map.Height <= 0 || map.TileWidth <= 0 || map.TileHeight <= 0)
            throw new InvalidDataException($"Map file '{path}' needs a positive size and tile size.");

        if (source is not null && (map.Layers ?? []).Any(l => l.Type == GroupLayerType))
            throw new InvalidDataException($"Map file '{path}' has group layers, which the game does not read; ungroup them in Tiled first.");

        var tilesets = (map.Tilesets ?? []).Select(t => ReadTileset(t, directory, path)).ToList();
        var layers = (map.Layers ?? []).Where(l => l.Type == TileLayerType).Select(l => ReadLayer(l, path)).ToList();

        foreach (var layer in layers.Where(l => l.Width != map.Width || l.Height != map.Height))
            throw new InvalidDataException($"Layer '{layer.Name}' in '{path}' must be {map.Width} x {map.Height} tiles.");

        var properties = ReadProperties(map.Properties);
        var objectLayers = (map.Layers ?? []).Where(l => l.Type == ObjectLayerType).Select(ReadObjectLayer).ToList();
        var remapped = TileRemapper.Remap(tilesets, layers, objectLayers, properties, path);

        return new TileMap(map.Width, map.Height, map.TileWidth, map.TileHeight, remapped.Tilesets, remapped.Layers, properties, remapped.ObjectLayers) { Source = source };
    }

    private static Tileset ReadTileset(TiledTilesetJson reference, string directory, string path)
    {
        var tileset = reference;
        var tilesetDirectory = directory;
        string? sourcePath = null;

        if (reference.Source is not null)
        {
            var tilesetPath = Path.GetFullPath(Path.Combine(directory, reference.Source));
            if (!File.Exists(tilesetPath))
                throw new FileNotFoundException($"Tileset '{reference.Source}' used by '{path}' does not exist.", tilesetPath);

            tileset = Deserialize(tilesetPath, TiledJsonContext.Default.TiledTilesetJson);
            tilesetDirectory = Path.GetDirectoryName(tilesetPath) ?? directory;
            sourcePath = tilesetPath;
        }

        return ToTileset(tileset, reference.FirstGid, tilesetDirectory, sourcePath, path);
    }

    public static Tileset ReadTileset(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Tileset '{path}' does not exist.", path);

        var fullPath = Path.GetFullPath(path);
        var tileset = Deserialize(fullPath, TiledJsonContext.Default.TiledTilesetJson);
        return ToTileset(tileset, 1, Path.GetDirectoryName(fullPath) ?? string.Empty, fullPath, fullPath);
    }

    private static Tileset ToTileset(TiledTilesetJson tileset, int firstGid, string tilesetDirectory, string? sourcePath, string path)
    {
        if (string.IsNullOrWhiteSpace(tileset.Image))
            throw new InvalidDataException($"Tileset with first gid {firstGid} in '{path}' has no image.");

        if (tileset.TileWidth <= 0 || tileset.TileHeight <= 0 || tileset.TileCount <= 0 || tileset.Columns <= 0)
            throw new InvalidDataException($"Tileset with first gid {firstGid} in '{path}' needs a tile size, tile count and columns.");

        return new Tileset(
            firstGid,
            tileset.Name ?? string.Empty,
            tileset.TileWidth,
            tileset.TileHeight,
            tileset.TileCount,
            tileset.Columns,
            Path.GetFullPath(Path.Combine(tilesetDirectory, tileset.Image)),
            ReadTileNames(tileset.Tiles),
            sourcePath);
    }

    private static Dictionary<int, string> ReadTileNames(List<TiledTileJson>? tiles) =>
        (tiles ?? [])
            .Select(t => (t.Id, Name: t.Properties?.FirstOrDefault(p => p.Name == TileNames.TileProperty)))
            .Where(t => t.Name is { Value.ValueKind: JsonValueKind.String })
            .Select(t => (t.Id, Name: t.Name!.Value.GetString() ?? string.Empty))
            .Where(t => t.Name.Length > 0)
            .ToDictionary(t => t.Id, t => t.Name);

    private static TileLayer ReadLayer(TiledLayerJson layer, string path)
    {
        var name = layer.Name ?? string.Empty;

        if (layer.Encoding is not null && layer.Encoding != "csv")
            throw new InvalidDataException($"Layer '{name}' in '{path}' must store its tiles as a plain array (CSV layer format).");

        var data = layer.Data ?? throw new InvalidDataException($"Layer '{name}' in '{path}' has no data.");

        if (data.Count != layer.Width * layer.Height)
            throw new InvalidDataException($"Layer '{name}' in '{path}' has {data.Count} tiles instead of {layer.Width * layer.Height}.");

        return new TileLayer(name, layer.Width, layer.Height, data.Select(g => (int)(g & GidMask)).ToArray(), data.Select(g => g & ~GidMask).ToArray());
    }

    private static ObjectLayer ReadObjectLayer(TiledLayerJson layer) =>
        new(layer.Name ?? string.Empty, (layer.Objects ?? []).Select(ReadObject).ToList());

    private static MapObject ReadObject(TiledObjectJson value) =>
        new(
            value.Id,
            value.Type ?? value.Class ?? string.Empty,
            value.Name ?? string.Empty,
            value.X,
            value.Y,
            value.Width,
            value.Height,
            ReadProperties(value.Properties),
            (int)(value.Gid & GidMask));

    private static Dictionary<string, string> ReadProperties(List<TiledPropertyJson>? properties) =>
        (properties ?? [])
            .Where(p => !string.IsNullOrEmpty(p.Name))
            .ToDictionary(p => p.Name!, p => p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() ?? string.Empty : p.Value.GetRawText());

    private static T Deserialize<T>(string path, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize(stream, typeInfo) ?? throw new InvalidDataException($"'{path}' is empty.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"'{path}' is not valid Tiled JSON: {exception.Message}", exception);
        }
    }
}
