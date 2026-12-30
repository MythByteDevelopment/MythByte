using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MythByte.Shared.Maps;

public static class TiledMapWriter
{
    private const uint GidMask = 0x0FFFFFFF;
    private const string TileLayerType = "tilelayer";
    private const string ObjectLayerType = "objectgroup";

    public static void Write(TileMap map, string path)
    {
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath) ?? string.Empty;
        var json = Format(map, directory);

        if (File.Exists(fullPath) && File.ReadAllText(fullPath).Contains("\r\n"))
            json = json.Replace("\n", "\r\n");

        Directory.CreateDirectory(directory);
        var temporaryPath = fullPath + ".tmp";
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, fullPath, true);
    }

    public static string Format(TileMap map, string directory) => TiledJsonWriter.Write(ToJson(map, directory));

    private static JsonObject ToJson(TileMap map, string directory)
    {
        var root = map.Source?.DeepClone() as JsonObject ?? NewMap(map);

        WriteTilesets(root, map, directory);
        WriteLayers(root, map);
        WriteProperties(root, MapProperties(map), true);

        return root;
    }

    private static JsonObject NewMap(TileMap map) => new()
    {
        ["compressionlevel"] = -1,
        ["height"] = map.Height,
        ["infinite"] = false,
        ["layers"] = new JsonArray(),
        ["nextlayerid"] = 1,
        ["nextobjectid"] = 1,
        ["orientation"] = "orthogonal",
        ["properties"] = new JsonArray(),
        ["renderorder"] = "right-down",
        ["tiledversion"] = "1.11.0",
        ["tileheight"] = map.TileHeight,
        ["tilesets"] = new JsonArray(),
        ["tilewidth"] = map.TileWidth,
        ["type"] = "map",
        ["version"] = "1.10",
        ["width"] = map.Width
    };

    private static void WriteTilesets(JsonObject root, TileMap map, string directory)
    {
        var tilesets = ArrayOf(root, "tilesets");

        for (var i = 0; i < map.Tilesets.Count; i++)
        {
            var tileset = map.Tilesets[i];
            if (i >= tilesets.Count)
                tilesets.Add((JsonNode)(tileset.SourcePath is null ? EmbeddedTileset(tileset, directory) : new JsonObject { ["firstgid"] = tileset.FirstGid }));

            var node = tilesets[i]!.AsObject();
            node["firstgid"] = tileset.FirstGid;

            if (tileset.SourcePath is not null)
                node["source"] = RelativePath(directory, tileset.SourcePath);
        }
    }

    private static JsonObject EmbeddedTileset(Tileset tileset, string directory)
    {
        var node = new JsonObject
        {
            ["columns"] = tileset.Columns,
            ["firstgid"] = tileset.FirstGid,
            ["image"] = RelativePath(directory, tileset.ImagePath),
            ["imageheight"] = (tileset.TileCount + tileset.Columns - 1) / tileset.Columns * tileset.TileHeight,
            ["imagewidth"] = tileset.Columns * tileset.TileWidth,
            ["margin"] = 0,
            ["name"] = tileset.Name,
            ["spacing"] = 0,
            ["tilecount"] = tileset.TileCount,
            ["tileheight"] = tileset.TileHeight
        };

        if (tileset.TileNames is { Count: > 0 } names)
            node["tiles"] = TiledTilesetWriter.NamedTiles(names);

        node["tilewidth"] = tileset.TileWidth;
        return node;
    }

    private static void WriteLayers(JsonObject root, TileMap map)
    {
        var layers = ArrayOf(root, "layers");
        var tileNodes = LayersOfType(layers, TileLayerType);
        var objectNodes = LayersOfType(layers, ObjectLayerType);
        var nextLayerId = Math.Max(IntOf(root, "nextlayerid"), HighestId(layers) + 1);
        var nextObjectId = Math.Max(IntOf(root, "nextobjectid"), map.ObjectLayers.SelectMany(l => l.Objects).Select(o => o.Id).DefaultIfEmpty(0).Max() + 1);

        for (var i = 0; i < map.Layers.Count; i++)
        {
            if (i >= tileNodes.Count)
            {
                var node = NewTileLayer(map.Layers[i].Name, map.Width, map.Height, nextLayerId++);
                var index = tileNodes.Count == 0 ? 0 : layers.IndexOf(tileNodes[^1]) + 1;
                layers.Insert(index, node);
                tileNodes.Add(node);
            }

            WriteTiles(tileNodes[i], map.Layers[i]);
        }

        for (var i = 0; i < map.ObjectLayers.Count; i++)
        {
            if (i >= objectNodes.Count)
            {
                var node = NewObjectLayer(map.ObjectLayers[i].Name, nextLayerId++);
                layers.Add((JsonNode)node);
                objectNodes.Add(node);
            }

            WriteObjects(objectNodes[i], map.ObjectLayers[i]);
        }

        root["nextlayerid"] = nextLayerId;
        root["nextobjectid"] = nextObjectId;
    }

    public static JsonObject NewTileLayer(string name, int width, int height, int id) => new()
    {
        ["data"] = new JsonArray(),
        ["height"] = height,
        ["id"] = id,
        ["name"] = name,
        ["opacity"] = 1,
        ["type"] = TileLayerType,
        ["visible"] = name is not (MapLayers.Collision or MapLayers.Encounter),
        ["width"] = width,
        ["x"] = 0,
        ["y"] = 0
    };

    public static JsonObject NewObjectLayer(string name, int id) => new()
    {
        ["draworder"] = "topdown",
        ["id"] = id,
        ["name"] = name,
        ["objects"] = new JsonArray(),
        ["opacity"] = 1,
        ["type"] = ObjectLayerType,
        ["visible"] = true,
        ["x"] = 0,
        ["y"] = 0
    };

    private static void WriteTiles(JsonObject node, TileLayer layer)
    {
        var data = new JsonArray();
        for (var y = 0; y < layer.Height; y++)
        {
            for (var x = 0; x < layer.Width; x++)
                data.Add((JsonNode)JsonValue.Create((uint)layer.GidAt(x, y) | layer.FlipAt(x, y)));
        }

        node["data"] = data;
    }

    private static void WriteObjects(JsonObject node, ObjectLayer layer)
    {
        var existing = ArrayOf(node, "objects").OfType<JsonObject>().DistinctBy(o => IntOf(o, "id")).ToDictionary(o => IntOf(o, "id"));
        var objects = new JsonArray();

        foreach (var mapObject in layer.Objects)
            objects.Add((JsonNode)ToJson(mapObject, existing.GetValueOrDefault(mapObject.Id)));

        node["objects"] = objects;
    }

    public static JsonObject ToJson(MapObject mapObject, JsonObject? existing)
    {
        var node = existing?.DeepClone() as JsonObject ?? new JsonObject
        {
            ["height"] = mapObject.Height,
            ["id"] = mapObject.Id,
            ["name"] = mapObject.Name,
            ["properties"] = new JsonArray(),
            ["rotation"] = 0,
            ["type"] = mapObject.Type,
            ["visible"] = true,
            ["width"] = mapObject.Width,
            ["x"] = mapObject.X,
            ["y"] = mapObject.Y
        };

        SetNumber(node, "x", mapObject.X);
        SetNumber(node, "y", mapObject.Y);
        SetNumber(node, "width", mapObject.Width);
        SetNumber(node, "height", mapObject.Height);
        node["name"] = mapObject.Name;
        node[node.ContainsKey("class") && !node.ContainsKey("type") ? "class" : "type"] = mapObject.Type;

        if (mapObject.Gid > 0)
            node["gid"] = (uint)mapObject.Gid | (node["gid"] is { } gid ? gid.GetValue<uint>() & ~GidMask : 0);

        WriteProperties(node, mapObject.Properties, false);
        return node;
    }

    private static Dictionary<string, string> MapProperties(TileMap map)
    {
        var properties = map.Properties
            .Where(p => !p.Key.StartsWith(TileNames.PropertyPrefix, StringComparison.Ordinal))
            .ToDictionary(p => p.Key, p => p.Value);

        foreach (var (name, value) in TileNameSync.NameProperties(map))
            properties[name] = value;

        return properties;
    }

    public static void WriteProperties(JsonObject owner, IReadOnlyDictionary<string, string> properties, bool tileNamesAreText)
    {
        var existing = (owner["properties"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Where(p => p["name"] is not null)
            .ToDictionary(p => p["name"]!.GetValue<string>(), p => p);

        if (properties.Count == 0 && existing.Count == 0)
        {
            owner.Remove("properties");
            return;
        }

        var nodes = properties
            .OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => (JsonNode)Property(p.Key, p.Value, existing.GetValueOrDefault(p.Key), tileNamesAreText))
            .ToArray();

        if (nodes.Length == 0)
            owner.Remove("properties");
        else
            owner["properties"] = new JsonArray(nodes);
    }

    private static JsonObject Property(string name, string value, JsonObject? existing, bool tileNamesAreText)
    {
        if (existing is not null && TextOf(existing["value"]) == value)
            return (JsonObject)existing.DeepClone();

        var existingType = existing?["type"]?.GetValue<string>();
        var isText = existingType == "string" || (tileNamesAreText && name.StartsWith(TileNames.PropertyPrefix, StringComparison.Ordinal));

        if (!isText && existingType is null or "int" && int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) && number.ToString(CultureInfo.InvariantCulture) == value)
            return Property(name, "int", JsonValue.Create(number));

        if (!isText && existingType is null or "bool" && value is "true" or "false")
            return Property(name, "bool", JsonValue.Create(value == "true"));

        if (existingType == "float" && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var fraction) && double.IsFinite(fraction))
            return Property(name, "float", JsonValue.Create(fraction));

        return Property(name, existingType is "color" or "file" ? existingType : "string", JsonValue.Create(value));
    }

    private static JsonObject Property(string name, string type, JsonNode value) => new() { ["name"] = name, ["type"] = type, ["value"] = value };

    private static string? TextOf(JsonNode? value) =>
        value is JsonValue text && text.TryGetValue<string>(out var result) ? result : value?.ToJsonString(TextOptions);

    private static readonly JsonSerializerOptions TextOptions = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static void SetNumber(JsonObject node, string name, double value)
    {
        if (node[name] is JsonValue current && current.TryGetValue<double>(out var number) && number.Equals(value))
            return;

        node[name] = value;
    }

    private static List<JsonObject> LayersOfType(JsonArray layers, string type) =>
        layers.OfType<JsonObject>().Where(l => l["type"]?.GetValue<string>() == type).ToList();

    private static int HighestId(JsonArray layers) => layers.OfType<JsonObject>().Select(l => IntOf(l, "id")).DefaultIfEmpty(0).Max();

    private static int IntOf(JsonObject node, string name) => node[name] is JsonValue value && value.TryGetValue<int>(out var number) ? number : 0;

    private static JsonArray ArrayOf(JsonObject node, string name)
    {
        if (node[name] is JsonArray array)
            return array;

        array = [];
        node[name] = array;
        return array;
    }

    private static string RelativePath(string directory, string path) => Path.GetRelativePath(directory, path).Replace('\\', '/');
}
