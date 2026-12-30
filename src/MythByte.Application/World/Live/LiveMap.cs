using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MythByte.Application.World.History;
using MythByte.Domain.Enums;
using MythByte.Shared.Localization;
using MythByte.Shared.Maps;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;

namespace MythByte.Application.World.Live;

public sealed class LiveMap : ILiveContent
{
    private const uint GidMask = 0x0FFFFFFF;
    private const string TileLayerType = "tilelayer";
    private const string ObjectLayerType = "objectgroup";
    private const int DataIndent = 3;

    private static readonly string[] CreatedLayers = [MapLayers.Ground, MapLayers.Decoration, MapLayers.Collision, MapLayers.Encounter];

    private readonly JsonObject _root;
    private readonly JsonArray _layers;
    private readonly JsonArray _tilesets;
    private readonly int _width;
    private readonly int _height;
    private readonly List<LiveTileLayer> _tileLayers = [];
    private readonly Dictionary<string, LiveTileLayer> _layersByName = new(StringComparer.Ordinal);
    private readonly Dictionary<int, JsonObject> _objects = [];
    private readonly Dictionary<int, JsonObject> _removedObjects = [];
    private readonly Dictionary<string, string> _properties;
    private readonly Dictionary<string, (JsonObject Node, Dictionary<int, string> Names)> _tileNames = new(StringComparer.Ordinal);
    private readonly LastEdits<int> _objectEdits = new();
    private readonly LastEdits<string> _propertyEdits = new();

    private LiveMap(JsonElement content)
    {
        _root = JsonObject.Create(content)!;
        _layers = ArrayOf("layers");
        _tilesets = ArrayOf("tilesets");
        _width = content.GetProperty("width").GetInt32();
        _height = content.GetProperty("height").GetInt32();
        _properties = ReadProperties(content);

        var elements = content.GetProperty("layers").EnumerateArray().ToList();
        for (var i = 0; i < elements.Count; i++)
        {
            switch (TextOf(elements[i], "type"))
            {
                case TileLayerType:
                    ReadTileLayer(elements[i], _layers[i]!.AsObject());
                    break;
                case ObjectLayerType:
                    ReadObjects(_layers[i]!.AsObject());
                    break;
            }
        }
    }

    public static LiveMap Read(string content)
    {
        try
        {
            using var document = JsonDocument.Parse(content);

            return new LiveMap(document.RootElement.Clone());
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException or KeyNotFoundException)
        {
            throw TextErrors.Invalid(WorldDocumentMessages.MapInvalid);
        }
    }

    public LiveApplied Apply(LiveBatch batch, int sequence, Guid editorId)
    {
        Validate(batch);

        var gids = Resolve(batch);
        var reader = HistoryReader();
        var history = new List<HistoryEdit>();
        var tileEdits = new List<LiveTileEdit>();
        foreach (var edit in batch.TileEdits)
        {
            var changes = new List<LiveTileChange>();
            var runs = TileLayer(edit.Layer).Apply(edit, gids, batch.SeenSequence, sequence, editorId, changes);
            AddTileHistory(history, edit, changes, reader);
            if (runs.Count > 0)
                tileEdits.Add(edit with { Runs = runs });
        }

        var objectEdits = batch.ObjectEdits.Where(e => _objectEdits.Accepts(e.Id, e.IsUndo, batch.SeenSequence, editorId)).ToList();
        foreach (var edit in objectEdits)
        {
            var before = _objects.GetValueOrDefault(edit.Id);
            var layerBefore = before is null ? null : LayerOf(before);
            ApplyObject(edit, gids);
            AddObjectHistory(history, edit, before, layerBefore, reader);
            _objectEdits.Set(edit.Id, sequence, editorId);
        }

        var propertyEdits = batch.PropertyEdits.Where(e => _propertyEdits.Accepts(e.Name, e.IsUndo, batch.SeenSequence, editorId)).ToList();
        foreach (var edit in propertyEdits)
        {
            var before = _properties.GetValueOrDefault(edit.Name);
            if (before != edit.Value)
                history.Add(new HistoryEdit(edit.Change, edit.IsUndo, WorldEditKind.Property, edit.Name, before, edit.Value));
            if (edit.Value is null)
                _properties.Remove(edit.Name);
            else
                _properties[edit.Name] = edit.Value;
            _propertyEdits.Set(edit.Name, sequence, editorId);
        }

        return new LiveApplied(batch with { TileEdits = tileEdits, ObjectEdits = objectEdits, PropertyEdits = propertyEdits }, history);
    }

    public string Write()
    {
        WriteTileNames();
        TiledMapWriter.WriteProperties(_root, _properties, true);

        var placeholders = _tileLayers.Select(_ => Guid.NewGuid().ToString("N")).ToList();
        for (var i = 0; i < _tileLayers.Count; i++)
            _tileLayers[i].Node["data"] = placeholders[i];

        var text = TiledJsonWriter.Write(_root);
        var result = new StringBuilder(text.Length + _tileLayers.Count * _width * _height * 3);
        var position = 0;
        for (var i = 0; i < _tileLayers.Count; i++)
        {
            var placeholder = '"' + placeholders[i] + '"';
            var start = text.IndexOf(placeholder, position, StringComparison.Ordinal);
            result.Append(text, position, start - position);
            WriteTiles(result, _tileLayers[i].Tiles);
            position = start + placeholder.Length;
        }

        return result.Append(text, position, text.Length - position).ToString();
    }

    private void AddTileHistory(List<HistoryEdit> history, LiveTileEdit edit, List<LiveTileChange> changes, HistoryTileReader reader)
    {
        changes.Sort((a, b) => a.Index.CompareTo(b.Index));
        for (var start = 0; start < changes.Count;)
        {
            var end = start + 1;
            while (end < changes.Count && changes[end].Index == changes[end - 1].Index + 1 && changes[end].Index % _width != 0)
                end++;

            var part = changes.GetRange(start, end - start);
            history.Add(new HistoryEdit(
                edit.Change,
                edit.IsUndo,
                WorldEditKind.Tile,
                edit.Layer,
                HistoryTiles.Write(part.Select(c => reader.Read(c.Before)).ToList()),
                HistoryTiles.Write(part.Select(c => reader.Read(c.After)).ToList()))
            {
                X = part[0].Index % _width,
                Y = part[0].Index / _width,
                Length = part.Count
            });
            start = end;
        }
    }

    private void AddObjectHistory(List<HistoryEdit> history, LiveObjectEdit edit, JsonObject? nodeBefore, string? layerBefore, HistoryTileReader reader)
    {
        var nodeAfter = _objects.GetValueOrDefault(edit.Id);
        var before = nodeBefore is null ? null : ToHistory(nodeBefore, layerBefore!, reader);
        var after = nodeAfter is null ? null : ToHistory(nodeAfter, LayerOf(nodeAfter), reader);
        var textBefore = before is null ? null : HistoryJson.Write(before);
        var textAfter = after is null ? null : HistoryJson.Write(after);
        if (textBefore == textAfter)
            return;

        var from = before is null ? ((int X, int Y)?)null : CellOf(before);
        var (x, y) = CellOf(after ?? before!);
        history.Add(new HistoryEdit(edit.Change, edit.IsUndo, WorldEditKind.Object, (after ?? before!).Layer, textBefore, textAfter)
        {
            Number = edit.Id,
            X = x,
            Y = y,
            FromX = from?.X,
            FromY = from?.Y
        });
    }

    private (int X, int Y) CellOf(HistoryObject value)
    {
        var top = value.Tile is null ? value.Y : value.Y - value.Height;

        return (CellOf(value.X, IntOf(_root, "tilewidth")), CellOf(top, IntOf(_root, "tileheight")));
    }

    private static int CellOf(double position, int size) => (int)Math.Floor(position / Math.Max(1, size));

    private static string LayerOf(JsonObject node) => node.Parent?.Parent?["name"]?.GetValue<string>() ?? MapLayers.Objects;

    private static HistoryObject ToHistory(JsonObject node, string layer, HistoryTileReader reader)
    {
        using var document = JsonDocument.Parse(node.ToJsonString());
        var element = document.RootElement;

        return new HistoryObject(
            layer,
            TextOf(element, "type") ?? TextOf(element, "class") ?? string.Empty,
            TextOf(element, "name") ?? string.Empty,
            NumberOf(element, "x"),
            NumberOf(element, "y"),
            NumberOf(element, "width"),
            NumberOf(element, "height"),
            new SortedDictionary<string, string>(ReadProperties(element), StringComparer.Ordinal),
            reader.Read(GidOf(node) & GidMask));
    }

    private HistoryTileReader HistoryReader()
    {
        var tilesets = _tilesets.OfType<JsonObject>().OrderByDescending(FirstGidOf).Select(n =>
        {
            var name = NameOf(n) ?? string.Empty;
            var names = _tileNames.TryGetValue(name, out var known) ? known.Names
                : _properties.TryGetValue(TileNames.PropertyName(name), out var text) ? TileNames.Parse(text)
                : [];
            var count = _properties.TryGetValue(OlderTileset.PropertyPrefix + name, out var value) && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0;

            return (First: FirstGidOf(n), Source: n["source"]?.GetValue<string>(), Name: name, Names: names, Count: count);
        }).ToList();

        return new HistoryTileReader(gid =>
        {
            var tile = (int)(gid & GidMask);
            var owner = tilesets.FirstOrDefault(t => t.First <= tile);
            if (owner.Name is null)
                return null;

            var id = tile - owner.First;
            return new HistoryTile(owner.Source, owner.Name, Math.Max(owner.Count, id + 1), id, owner.Names.GetValueOrDefault(id), gid & ~GidMask);
        });
    }

    private void Validate(LiveBatch batch)
    {
        var size = (long)_width * _height;
        var valid = LiveBatchRules.IsValid(batch)
            && batch.NodeEdits.Count == 0 && batch.FieldEdits.Count == 0
            && batch.TileEdits.All(e => (_layersByName.ContainsKey(e.Layer) || CreatedLayers.Contains(e.Layer)) && IsInside(e.Runs, size))
            && batch.ObjectEdits.All(e => e.Layer == MapLayers.Objects || FindObjectLayer(e.Layer) is not null)
            && !HasUnusableTileset(batch);

        if (!valid)
            throw TextErrors.Invalid(WorldDocumentMessages.EditInvalid);
    }

    private static bool IsInside(IReadOnlyList<int> runs, long size)
    {
        for (var i = 0; i < runs.Count; i += LiveTileEdit.RunLength)
        {
            if ((long)runs[i] + runs[i + 1] > size)
                return false;
        }

        return true;
    }

    private bool HasUnusableTileset(LiveBatch batch) =>
        batch.Tilesets.Any(t => FindTileset(t) is null && (t.Source is null || _tilesets.OfType<JsonObject>().Any(n => NameOf(n) == t.Name) || batch.Tilesets.Count(o => o.Name == t.Name) > 1));

    private uint[] Resolve(LiveBatch batch)
    {
        var tilesets = new List<(JsonObject Node, Dictionary<int, string> Names)>();
        foreach (var tileset in batch.Tilesets)
        {
            tilesets.Add((FindTileset(tileset) ?? AddTileset(tileset), NamesOf(tileset)));
            _tileNames[tileset.Name] = tilesets[^1];
            RaiseTileCount(tileset);
        }

        var ids = batch.Tiles.Select(t => IdOf(t, batch.Tilesets[t.Tileset], tilesets[t.Tileset].Names)).ToArray();
        for (var i = 0; i < ids.Length; i++)
            MakeRoom(tilesets[batch.Tiles[i].Tileset].Node, ids[i]);

        return batch.Tiles.Select((t, i) => (uint)(FirstGidOf(tilesets[t.Tileset].Node) + ids[i]) | t.Flip).ToArray();
    }

    private static int IdOf(LiveTile tile, LiveTileset tileset, Dictionary<int, string> names)
    {
        if (tile.Name is not { } name)
            return tile.Id;

        if (names.TryGetValue(tile.Id, out var known) && known == name)
            return tile.Id;

        foreach (var (id, other) in names)
        {
            if (other == name)
                return id;
        }

        if (known is null)
        {
            names[tile.Id] = name;
            return tile.Id;
        }

        var free = Math.Max(tileset.TileCount, names.Keys.Max() + 1);
        names[free] = name;
        return free;
    }

    private Dictionary<int, string> NamesOf(LiveTileset tileset)
    {
        if (_tileNames.TryGetValue(tileset.Name, out var known))
            return known.Names;

        return _properties.TryGetValue(TileNames.PropertyName(tileset.Name), out var value) ? TileNames.Parse(value) : [];
    }

    private void RaiseTileCount(LiveTileset tileset)
    {
        var name = OlderTileset.PropertyPrefix + tileset.Name;
        if (!_properties.TryGetValue(name, out var value) || !int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var count) || count < tileset.TileCount)
            _properties[name] = tileset.TileCount.ToString(CultureInfo.InvariantCulture);
    }

    private JsonObject? FindTileset(LiveTileset tileset) =>
        _tilesets.OfType<JsonObject>().FirstOrDefault(n => tileset.Source is null
            ? n["source"] is null && n["name"]?.GetValue<string>() == tileset.Name
            : n["source"]?.GetValue<string>() == tileset.Source);

    private string? NameOf(JsonObject tileset) =>
        _tileNames.Where(t => ReferenceEquals(t.Value.Node, tileset)).Select(t => t.Key).FirstOrDefault()
        ?? tileset["name"]?.GetValue<string>()
        ?? Path.GetFileNameWithoutExtension(tileset["source"]?.GetValue<string>());

    private JsonObject AddTileset(LiveTileset tileset)
    {
        var largest = _properties
            .Where(p => p.Key.StartsWith(OlderTileset.PropertyPrefix, StringComparison.Ordinal))
            .Select(p => int.TryParse(p.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count) ? count : 0)
            .Append(1)
            .Max();
        var last = _tilesets.OfType<JsonObject>().Select(FirstGidOf).DefaultIfEmpty(1 - largest).Max();
        var node = new JsonObject
        {
            ["firstgid"] = Math.Max(Math.Max(1, last + largest), UsedGids().DefaultIfEmpty(0).Max() + 1),
            ["source"] = tileset.Source
        };
        _tilesets.Add((JsonNode)node);
        return node;
    }

    private void MakeRoom(JsonObject tileset, int id)
    {
        var first = FirstGidOf(tileset);
        var next = _tilesets.OfType<JsonObject>().Select(FirstGidOf).Where(g => g > first).DefaultIfEmpty(int.MaxValue).Min();
        var needed = first + id + 1;
        if (needed <= next)
            return;

        var shift = (uint)(needed - next);
        foreach (var layer in _tileLayers)
        {
            for (var i = 0; i < layer.Tiles.Length; i++)
            {
                if ((layer.Tiles[i] & GidMask) >= next)
                    layer.Tiles[i] += shift;
            }
        }

        foreach (var node in _objects.Values.Concat(_removedObjects.Values).Where(o => (GidOf(o) & GidMask) >= next))
            node["gid"] = GidOf(node) + shift;

        foreach (var node in _tilesets.OfType<JsonObject>().Where(t => FirstGidOf(t) >= next))
            node["firstgid"] = FirstGidOf(node) + (int)shift;
    }

    private HashSet<int> UsedGids()
    {
        var used = new HashSet<int>();
        foreach (var layer in _tileLayers)
        {
            var previous = 0u;
            foreach (var tile in layer.Tiles)
            {
                if (tile == previous)
                    continue;

                previous = tile;
                used.Add((int)(tile & GidMask));
            }
        }

        used.UnionWith(_objects.Values.Select(o => (int)(GidOf(o) & GidMask)));
        used.Remove(0);
        return used;
    }

    private void ApplyObject(LiveObjectEdit edit, uint[] gids)
    {
        var existing = _objects.GetValueOrDefault(edit.Id);
        if (edit.Object is not { } value)
        {
            if (existing is null)
                return;

            existing.Parent!.AsArray().Remove(existing);
            _objects.Remove(edit.Id);
            _removedObjects[edit.Id] = existing;
            return;
        }

        var gid = value.Tile == LiveTileEdit.Empty ? 0 : (int)(gids[value.Tile] & GidMask);
        var mapObject = new MapObject(edit.Id, value.Type, value.Name, value.X, value.Y, value.Width, value.Height, value.Properties, gid);
        var node = TiledMapWriter.ToJson(mapObject, existing ?? _removedObjects.GetValueOrDefault(edit.Id));

        if (existing is not null)
        {
            var siblings = existing.Parent!.AsArray();
            siblings[siblings.IndexOf(existing)] = node;
        }
        else
        {
            ObjectLayer(edit.Layer).Add((JsonNode)node);
            _removedObjects.Remove(edit.Id);
            _root["nextobjectid"] = Math.Max(IntOf(_root, "nextobjectid"), edit.Id + 1);
        }

        _objects[edit.Id] = node;
    }

    private JsonObject? FindObjectLayer(string name) =>
        _layers.OfType<JsonObject>().FirstOrDefault(l => l["type"]?.GetValue<string>() == ObjectLayerType && l["name"]?.GetValue<string>() == name);

    private JsonArray ObjectLayer(string name)
    {
        var layer = FindObjectLayer(name);
        if (layer is null)
        {
            layer = TiledMapWriter.NewObjectLayer(name, NextLayerId());
            _layers.Add((JsonNode)layer);
        }

        if (layer["objects"] is not JsonArray objects)
        {
            objects = [];
            layer["objects"] = objects;
        }

        return objects;
    }

    private LiveTileLayer TileLayer(string name)
    {
        if (_layersByName.TryGetValue(name, out var layer))
            return layer;

        layer = new LiveTileLayer(TiledMapWriter.NewTileLayer(name, _width, _height, NextLayerId()), new uint[_width * _height]);
        _layers.Insert(_tileLayers.Count == 0 ? 0 : _layers.IndexOf(_tileLayers[^1].Node) + 1, layer.Node);
        _tileLayers.Add(layer);
        _layersByName[name] = layer;
        return layer;
    }

    private int NextLayerId()
    {
        var id = Math.Max(IntOf(_root, "nextlayerid"), _layers.OfType<JsonObject>().Select(l => IntOf(l, "id")).DefaultIfEmpty(0).Max() + 1);
        _root["nextlayerid"] = id + 1;
        return id;
    }

    private void WriteTileNames()
    {
        if (_tileNames.Count == 0)
            return;

        var used = UsedGids();
        var firstGids = _tilesets.OfType<JsonObject>().Select(FirstGidOf).Order().ToList();
        foreach (var (tileset, (node, names)) in _tileNames)
        {
            var first = FirstGidOf(node);
            var next = firstGids.Where(g => g > first).DefaultIfEmpty(int.MaxValue).Min();
            var usedNames = names.Where(n => first + n.Key < next && used.Contains(first + n.Key)).ToList();
            if (usedNames.Count == 0)
                _properties.Remove(TileNames.PropertyName(tileset));
            else
                _properties[TileNames.PropertyName(tileset)] = TileNames.Format(usedNames);
        }
    }

    private void WriteTiles(StringBuilder result, uint[] tiles)
    {
        result.Append("[\n");
        for (var i = 0; i < tiles.Length; i++)
        {
            if (i % _width == 0)
                result.Append(' ', DataIndent + 1);

            result.Append(tiles[i]);
            if (i < tiles.Length - 1)
                result.Append(i % _width == _width - 1 ? ",\n" : ",");
        }

        result.Append('\n').Append(' ', DataIndent).Append(']');
    }

    private void ReadTileLayer(JsonElement element, JsonObject node)
    {
        var tiles = element.GetProperty("data").EnumerateArray().Select(t => t.GetUInt32()).ToArray();
        if (tiles.Length != _width * _height)
            throw new FormatException("A tile layer does not have the size of the map.");

        var layer = new LiveTileLayer(node, tiles);
        _tileLayers.Add(layer);
        _layersByName.TryAdd(TextOf(element, "name") ?? string.Empty, layer);
    }

    private void ReadObjects(JsonObject layer)
    {
        foreach (var node in (layer["objects"] as JsonArray ?? []).OfType<JsonObject>())
            _objects.TryAdd(IntOf(node, "id"), node);
    }

    private static Dictionary<string, string> ReadProperties(JsonElement content)
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!content.TryGetProperty("properties", out var list))
            return properties;

        foreach (var property in list.EnumerateArray())
        {
            if (TextOf(property, "name") is { Length: > 0 } name && property.TryGetProperty("value", out var value))
                properties[name] = value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();
        }

        return properties;
    }

    private JsonArray ArrayOf(string name)
    {
        if (_root[name] is JsonArray array)
            return array;

        array = [];
        _root[name] = array;
        return array;
    }

    private static int FirstGidOf(JsonObject tileset) => IntOf(tileset, "firstgid");

    private static uint GidOf(JsonObject node) => node["gid"] is JsonValue value && value.TryGetValue<uint>(out var gid) ? gid : 0;

    private static double NumberOf(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    private static int IntOf(JsonObject node, string name) => node[name] is JsonValue value && value.TryGetValue<int>(out var number) ? number : 0;

    private static string? TextOf(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
