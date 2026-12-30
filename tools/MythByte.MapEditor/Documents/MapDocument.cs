using MythByte.MapEditor.Content;
using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Documents;

public class MapDocument : IEditTarget
{
    public const int TileSize = 64;

    private const int FirstObjectId = 1_000_000;
    private const int LastObjectId = 1_000_000_000;

    private static readonly string[] RequiredLayers = [MapLayers.Ground, MapLayers.Decoration, MapLayers.Collision, MapLayers.Encounter];

    private readonly TilesetLibrary _library;
    private readonly Dictionary<string, (int[] Gids, uint[] Flips)> _tiles = new(StringComparer.Ordinal);
    private readonly Dictionary<(int Gid, uint Flip), PlacedTile> _placedTiles = [];
    private readonly Dictionary<PlacedTile, int> _gids = [];
    private readonly Dictionary<TileRef, PlacedTile> _brushTiles = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyList<MissingTile> _missing = [];
    private int _missingRevision = -1;

    private MapDocument(Guid id, string name, TileMap map, TilesetLibrary library, int undoSteps)
    {
        Id = id;
        Name = name;
        _library = library;
        Edits = new EditTracker(this, undoSteps);
        var spread = TilesetSpacing.Spread(map);
        Map = spread.With(spread.Tilesets, EditableLayers(spread), ObjectLayersOf(spread), spread.Properties);
        Objects = AllObjects(Map.ObjectLayers);
    }

    public Guid Id { get; }
    public string Name { get; private set; }
    public TileMap Map { get; private set; }
    public EditTracker Edits { get; }
    public bool IsStroking => Edits.IsOpen;
    public HashSet<EditKey>? ChangedKeys { get; set; }
    public int Revision { get; private set; }
    public IReadOnlyList<MapObject> Objects { get; private set; } = [];

    public IReadOnlyList<MissingTile> MissingTiles
    {
        get
        {
            if (_missingRevision != Revision)
            {
                _missing = MissingTile.FindIn(Map);
                _missingRevision = Revision;
            }

            return _missing;
        }
    }

    public static TileMap NewMap(int width, int height)
    {
        var properties = new Dictionary<string, string>
        {
            [TileMap.SpawnXProperty] = (width / 2).ToString(),
            [TileMap.SpawnYProperty] = (height / 2).ToString()
        };
        return new TileMap(width, height, TileSize, TileSize, [], RequiredLayers.Select(l => new TileLayer(l, width, height, new int[width * height])).ToList(), properties, [new ObjectLayer(MapLayers.Objects, [])]);
    }

    public static MapDocument Open(Guid id, string name, TileMap map, TilesetLibrary library, int undoSteps) => new(id, name, map, library, undoSteps);

    public void Rename(string name) => Name = name;

    public int GidAt(string layer, int x, int y) => Map.IsInside(x, y) ? _tiles[layer].Gids[y * Map.Width + x] : 0;

    public TileRef? TileAt(string layer, int x, int y)
    {
        var gid = GidAt(layer, x, y);
        return Map.TilesetFor(gid) is { } tileset ? new TileRef(KeyOf(tileset), gid - tileset.FirstGid) : null;
    }

    public (Tileset Tileset, int Gid)? Resolve(TileRef tile)
    {
        var tileset = FindTileset(tile.TilesetKey);
        return tileset is null || tile.TileId >= tileset.TileCount ? null : (tileset, tileset.FirstGid + tile.TileId);
    }

    public (Tileset Tileset, int Gid)? Resolve(PlacedTile tile)
    {
        if (FindTileset(tile.TilesetKey) is not { } tileset)
            return null;

        var id = tile.Name is { } name && TileNames.ByName(tileset.TileNames).TryGetValue(name, out var named) ? named : tile.TileId;
        return id >= tileset.TileCount ? null : (tileset, tileset.FirstGid + id);
    }

    public Tileset? FindTileset(string key) => Map.Tilesets.FirstOrDefault(t => KeyOf(t) == key) ?? _library.Find(key);

    public void BeginStroke() => Edits.Begin();

    public void SetTile(string layer, int x, int y, TileRef? tile)
    {
        if (!Map.IsInside(x, y))
            return;

        var index = y * Map.Width + x;
        var placed = tile is null ? null : PlacedOf(tile);
        var (gids, flips) = _tiles[layer];
        if (gids[index] == GidOf(placed) && flips[index] == 0)
            return;

        Edits.Write(EditKey.Tile(layer, index), placed);
    }

    public bool EndStroke() => Edits.End();

    public MapObject AddObject(string type, double x, double y, double width, double height, IReadOnlyDictionary<string, string> properties)
    {
        int id;
        do
            id = Random.Shared.Next(FirstObjectId, LastObjectId);
        while (Objects.Any(o => o.Id == id));

        var added = new MapObject(id, type, string.Empty, x, y, width, height, properties);
        var layer = Map.ObjectLayers.FirstOrDefault(l => l.Name == MapLayers.Objects) ?? Map.ObjectLayers[0];
        Edit((EditKey.Object(id), new PlacedObject(layer.Name, added, null)));
        return added;
    }

    public void UpdateObject(MapObject changed)
    {
        if (Get(EditKey.Object(changed.Id)) is PlacedObject placed)
            Edit((EditKey.Object(changed.Id), placed with { Object = changed }));
    }

    public void DeleteObject(int id)
    {
        if (Get(EditKey.Object(id)) is not null)
            Edit((EditKey.Object(id), null));
    }

    public void SetSpawn(int x, int y)
    {
        if (Map.IsInside(x, y) && Map.Spawn != (x, y))
            Edit((EditKey.Property(TileMap.SpawnXProperty), x.ToString()), (EditKey.Property(TileMap.SpawnYProperty), y.ToString()));
    }

    public void Edit(params IEnumerable<(EditKey Key, object? Value)> changes) => Edit(changes, false);

    public void Revert(IEnumerable<(EditKey Key, object? Value)> changes) => Edit(changes, true);

    private void Edit(IEnumerable<(EditKey Key, object? Value)> changes, bool reverts)
    {
        Edits.Begin(reverts);
        try
        {
            foreach (var (key, value) in changes)
                Edits.Write(key, value);
        }
        finally
        {
            Edits.End();
        }
    }

    public object? Get(EditKey key)
    {
        switch (key.Kind)
        {
            case EditKind.Tile:
                var (gids, flips) = _tiles[key.Name];
                return PlacedAt(gids[key.Id], flips[key.Id]);
            case EditKind.Object:
                foreach (var layer in Map.ObjectLayers)
                {
                    if (layer.Objects.FirstOrDefault(o => o.Id == key.Id) is { } found)
                        return new PlacedObject(layer.Name, found, PlacedAt(found.Gid, 0));
                }

                return null;
            case EditKind.Property:
                return Map.Properties.GetValueOrDefault(key.Name);
            default:
                throw new ArgumentOutOfRangeException(nameof(key), key.Kind, null);
        }
    }

    public void Set(EditKey key, object? value)
    {
        Revision++;
        ChangedKeys?.Add(key);
        switch (key.Kind)
        {
            case EditKind.Tile:
                var tile = (PlacedTile?)value;
                var gid = GidOf(tile);
                var (gids, flips) = _tiles[key.Name];
                gids[key.Id] = gid;
                flips[key.Id] = tile?.Flip ?? 0;
                break;
            case EditKind.Object:
                SetObject(key, (PlacedObject?)value);
                break;
            case EditKind.Property:
                SetProperty(key.Name, (string?)value);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(key), key.Kind, null);
        }
    }

    public bool HasLayer(string layer) => _tiles.ContainsKey(layer);

    public IReadOnlyList<(EditKey Key, object? Value)> DifferencesFrom(MapDocument server)
    {
        var differences = new List<(EditKey, object?)>();
        foreach (var (layer, (gids, flips)) in _tiles)
        {
            if (!server._tiles.TryGetValue(layer, out var other))
                continue;

            var gidsHere = new Dictionary<int, int> { [0] = 0 };
            for (var index = 0; index < gids.Length; index++)
            {
                if (!gidsHere.TryGetValue(other.Gids[index], out var gid))
                    gidsHere[other.Gids[index]] = gid = GidOf(server.PlacedAt(other.Gids[index], 0));

                if ((gid != gids[index] || other.Flips[index] != flips[index]) && !Edits.IsPending(EditKey.Tile(layer, index)))
                    differences.Add((EditKey.Tile(layer, index), server.PlacedAt(other.Gids[index], other.Flips[index])));
            }
        }

        var others = server.Objects.Concat(Objects).Select(o => EditKey.Object(o.Id))
            .Concat(server.Map.Properties.Keys.Concat(Map.Properties.Keys).Where(IsSetting).Select(EditKey.Property))
            .Distinct();
        differences.AddRange(others.Where(k => !Edits.IsPending(k) && !Equals(Get(k), server.Get(k))).Select(k => (k, server.Get(k))));
        differences.AddRange(Edits.WaitingServerValues().Select(e => (e.Key, Known: e.ServerValue, Now: server.Get(e.Key))).Where(e => !Equals(e.Known, e.Now)).Select(e => (e.Key, e.Now)));
        return differences;
    }

    public static string KeyOf(Tileset tileset) => tileset.SourcePath ?? EmbeddedKey(tileset.Name);

    public static string EmbeddedKey(string name) => "embedded:" + name;

    private static bool IsSetting(string property) =>
        !property.StartsWith(TileNames.PropertyPrefix, StringComparison.Ordinal) && !property.StartsWith(OlderTileset.PropertyPrefix, StringComparison.Ordinal);

    private PlacedTile PlacedOf(TileRef tile)
    {
        if (!_brushTiles.TryGetValue(tile, out var placed))
            _brushTiles[tile] = placed = new PlacedTile(tile.TilesetKey, tile.TileId, FindTileset(tile.TilesetKey)?.TileNames?.GetValueOrDefault(tile.TileId), 0);

        return placed;
    }

    private PlacedTile? PlacedAt(int gid, uint flip)
    {
        if (gid == 0)
            return null;

        if (_placedTiles.TryGetValue((gid, flip), out var placed))
            return placed;

        var tileset = Map.OwnerOf(gid) ?? throw new InvalidDataException($"Map '{Name}' has a tile without a tileset.");
        var id = gid - tileset.FirstGid;
        placed = new PlacedTile(KeyOf(tileset), id, tileset.TileNames?.GetValueOrDefault(id) ?? tileset.MissingNames?.GetValueOrDefault(id), flip);
        _placedTiles[(gid, flip)] = placed;
        return placed;
    }

    private int GidOf(PlacedTile? tile)
    {
        if (tile is null)
            return 0;

        if (_gids.TryGetValue(tile, out var gid))
            return gid;

        var tileset = Map.Tilesets.FirstOrDefault(t => KeyOf(t) == tile.TilesetKey) ?? AddTileset(tile.TilesetKey);
        gid = tileset.FirstGid + IdIn(tileset, tile);
        _gids[tile] = gid;
        return gid;
    }

    private Tileset AddTileset(string key)
    {
        var tileset = _library.Find(key) ?? throw new InvalidDataException($"Map '{Name}' uses tileset '{Path.GetFileName(key)}', which is not on this computer. Update the map editor, or pull the latest version from Git and reload.");
        if (Map.Tilesets.Any(t => t.Name == tileset.Name))
            throw new InvalidOperationException($"This map already uses another tileset named '{tileset.Name}'. Give every tileset its own name.");

        var added = tileset with { FirstGid = Map.Tilesets.Select(t => t.FirstGid + (t.NextGid - t.FirstGid + TilesetSpacing.Wide - 1) / TilesetSpacing.Wide * TilesetSpacing.Wide).DefaultIfEmpty(1).Max() };
        SetTilesets([.. Map.Tilesets, added]);
        return added;
    }

    private int IdIn(Tileset tileset, PlacedTile tile)
    {
        if (tile.Name is not { } name || tileset.TileNames?.GetValueOrDefault(tile.TileId) == name)
            return tile.TileId;

        if (TileNames.ByName(tileset.TileNames).TryGetValue(name, out var id))
            return id;

        var missing = tileset.MissingNames ?? new Dictionary<int, string>();
        if (missing.Where(m => m.Value == name).Select(m => (int?)m.Key).FirstOrDefault() is { } known)
            return known;

        id = tileset.NextGid - tileset.FirstGid;
        var changed = tileset with { MissingNames = new Dictionary<int, string>(missing) { [id] = name } };
        SetTilesets(Map.Tilesets.Select(t => ReferenceEquals(t, tileset) ? changed : t).ToList());
        return id;
    }

    private void SetTilesets(IReadOnlyList<Tileset> tilesets) => Map = Map.With(tilesets, Map.Layers, Map.ObjectLayers, Map.Properties);

    private void SetProperty(string name, string? value)
    {
        var properties = new Dictionary<string, string>(Map.Properties);
        if (value is null)
            properties.Remove(name);
        else
            properties[name] = value;
        Map = Map.With(Map.Tilesets, Map.Layers, Map.ObjectLayers, properties);
    }

    private void SetObject(EditKey key, PlacedObject? value)
    {
        var placed = value is null ? null : value.Object with { Gid = GidOf(value.Tile) };
        var known = Map.ObjectLayers.Any(l => l.Objects.Any(o => o.Id == key.Id));
        var target = known || value is null ? null : Map.ObjectLayers.FirstOrDefault(l => l.Name == value.Layer) ?? Map.ObjectLayers[0];
        var layers = Map.ObjectLayers.Select(l => new ObjectLayer(l.Name, Changed(l, ReferenceEquals(l, target)))).ToList();
        Map = Map.With(Map.Tilesets, Map.Layers, layers, Map.Properties);
        Objects = AllObjects(layers);

        List<MapObject> Changed(ObjectLayer layer, bool adds)
        {
            var objects = layer.Objects.Where(o => o.Id != key.Id || placed is not null).Select(o => o.Id == key.Id ? placed! : o).ToList();
            if (adds)
                objects.Add(placed!);

            return objects;
        }
    }

    private List<TileLayer> EditableLayers(TileMap map)
    {
        var layers = new List<TileLayer>();
        foreach (var layer in map.Layers)
        {
            var gids = new int[map.Width * map.Height];
            var flips = new uint[map.Width * map.Height];
            for (var i = 0; i < gids.Length; i++)
            {
                gids[i] = layer.GidAt(i % map.Width, i / map.Width);
                flips[i] = layer.FlipAt(i % map.Width, i / map.Width);
            }

            _tiles.TryAdd(layer.Name, (gids, flips));
            layers.Add(new TileLayer(layer.Name, map.Width, map.Height, gids, flips));
        }

        foreach (var name in RequiredLayers.Where(n => !_tiles.ContainsKey(n)))
        {
            var gids = new int[map.Width * map.Height];
            var flips = new uint[map.Width * map.Height];
            _tiles[name] = (gids, flips);
            layers.Add(new TileLayer(name, map.Width, map.Height, gids, flips));
        }

        return layers;
    }

    private static List<MapObject> AllObjects(IReadOnlyList<ObjectLayer> layers) => layers.SelectMany(l => l.Objects).OrderBy(o => o.Y).ThenBy(o => o.Id).ToList();

    private static IReadOnlyList<ObjectLayer> ObjectLayersOf(TileMap map) =>
        map.ObjectLayers.Count > 0 ? map.ObjectLayers : [new ObjectLayer(MapLayers.Objects, [])];
}
