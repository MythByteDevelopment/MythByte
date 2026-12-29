using MythByte.MapEditor.Content;
using MythByte.Shared.Maps;
using MythByte.Shared.World;

namespace MythByte.MapEditor.Documents;

public class MapDocument
{
    public const int TileSize = 64;

    private static readonly string[] RequiredLayers = [MapLayers.Ground, MapLayers.Decoration, MapLayers.Collision, MapLayers.Encounter];

    private readonly Dictionary<string, (int[] Gids, uint[] Flips)> _tiles = new(StringComparer.Ordinal);
    private Dictionary<(string Layer, int Index), TileChange>? _stroke;
    private IReadOnlyList<Tileset> _strokeTilesets = [];
    private IReadOnlyList<MissingTile> _missing = [];
    private int _missingState = -1;

    private MapDocument(Guid? id, string name, int version, TileMap map, int undoSteps)
    {
        Id = id;
        Name = name;
        Version = version;
        History = new EditHistory(undoSteps);
        Map = map.With(map.Tilesets, EditableLayers(map), ObjectLayersOf(map), map.Properties);
        Objects = AllObjects(Map.ObjectLayers);
    }

    public Guid? Id { get; private set; }
    public string Name { get; private set; }
    public int Version { get; private set; }
    public TileMap Map { get; private set; }
    public EditHistory History { get; }
    public bool IsDirty => History.IsDirty;
    public bool IsStroking => _stroke is not null;
    public IReadOnlyList<MapObject> Objects { get; private set; } = [];

    public IReadOnlyList<MissingTile> MissingTiles
    {
        get
        {
            if (_missingState != History.State)
            {
                _missing = MissingTile.FindIn(Map);
                _missingState = History.State;
            }

            return _missing;
        }
    }

    public static MapDocument Create(string name, int width, int height, int undoSteps)
    {
        var properties = new Dictionary<string, string>
        {
            [TileMap.SpawnXProperty] = (width / 2).ToString(),
            [TileMap.SpawnYProperty] = (height / 2).ToString()
        };
        var document = new MapDocument(null, name, 0, new TileMap(width, height, TileSize, TileSize, [], [], properties), undoSteps);
        document.History.MarkUnsaved();
        return document;
    }

    public static MapDocument Open(Guid? id, string name, int version, TileMap map, int undoSteps) => new(id, name, version, map, undoSteps);

    public void Rename(string name) => Name = name;

    public void MarkSaved(WorldDocumentSummary saved)
    {
        Id = saved.Id;
        Name = saved.Name;
        Version = saved.Version;
        History.MarkSaved();
    }

    public int GidAt(string layer, int x, int y) => Map.IsInside(x, y) ? _tiles[layer].Gids[y * Map.Width + x] : 0;

    public TileRef? TileAt(string layer, int x, int y)
    {
        var gid = GidAt(layer, x, y);
        return Map.TilesetFor(gid) is { } tileset ? new TileRef(KeyOf(tileset), gid - tileset.FirstGid) : null;
    }

    public (Tileset Tileset, int Gid)? Resolve(TileRef tile, TilesetLibrary library)
    {
        var tileset = Map.Tilesets.FirstOrDefault(t => KeyOf(t) == tile.TilesetKey) ?? library.Find(tile.TilesetKey);
        return tileset is null || tile.TileId >= tileset.TileCount ? null : (tileset, tileset.FirstGid + tile.TileId);
    }

    public void BeginStroke()
    {
        if (IsStroking)
            throw new InvalidOperationException("A stroke is already being drawn.");

        _stroke = [];
        _strokeTilesets = Map.Tilesets;
    }

    public void SetTile(string layer, int x, int y, TileRef? tile, TilesetLibrary library)
    {
        if (_stroke is null)
            throw new InvalidOperationException("Start a stroke before changing tiles.");

        if (!Map.IsInside(x, y))
            return;

        var gid = tile is null ? 0 : GidFor(tile, library);
        var index = y * Map.Width + x;
        var (gids, flips) = _tiles[layer];
        if (gids[index] == gid && flips[index] == 0)
            return;

        _stroke[(layer, index)] = _stroke.TryGetValue((layer, index), out var change)
            ? change with { AfterGid = gid }
            : new TileChange(layer, index, gids[index], flips[index], gid);
        SetRaw(layer, index, gid, 0);
    }

    public bool EndStroke()
    {
        if (_stroke is null)
            return false;

        var changes = _stroke.Values.Where(c => c.BeforeGid != c.AfterGid || c.BeforeFlip != 0).ToList();
        _stroke = null;

        if (changes.Count == 0)
        {
            SetTilesets(_strokeTilesets);
            return false;
        }

        History.Add(new TileEdit(changes, _strokeTilesets, Map.Tilesets));
        return true;
    }

    public MapObject AddObject(string type, double x, double y, double width, double height, IReadOnlyDictionary<string, string> properties)
    {
        var id = Map.ObjectLayers.SelectMany(l => l.Objects).Select(o => o.Id).DefaultIfEmpty(0).Max() + 1;
        var added = new MapObject(id, type, string.Empty, x, y, width, height, properties);
        var target = Map.ObjectLayers.FirstOrDefault(l => l.Name == MapLayers.Objects) ?? Map.ObjectLayers[0];
        ChangeObjects((layer, objects) => ReferenceEquals(layer, target) ? objects.Append(added) : objects);
        return added;
    }

    public void UpdateObject(MapObject changed) => ChangeObjects((_, objects) => objects.Select(o => o.Id == changed.Id ? changed : o));

    public void DeleteObject(int id) => ChangeObjects((_, objects) => objects.Where(o => o.Id != id));

    public void SetSpawn(int x, int y)
    {
        if (!Map.IsInside(x, y) || Map.Spawn == (x, y))
            return;

        var after = new Dictionary<string, string>(Map.Properties)
        {
            [TileMap.SpawnXProperty] = x.ToString(),
            [TileMap.SpawnYProperty] = y.ToString()
        };
        Do(new PropertiesEdit(Map.Properties, after));
    }

    public void Undo()
    {
        if (!IsStroking)
            History.Undo(this);
    }

    public void Redo()
    {
        if (!IsStroking)
            History.Redo(this);
    }

    public static string KeyOf(Tileset tileset) => tileset.SourcePath ?? "embedded:" + tileset.Name;

    internal void SetRaw(string layer, int index, int gid, uint flip)
    {
        var (gids, flips) = _tiles[layer];
        gids[index] = gid;
        flips[index] = flip;
    }

    internal void SetTilesets(IReadOnlyList<Tileset> tilesets) => Map = Map.With(tilesets, Map.Layers, Map.ObjectLayers, Map.Properties);

    internal void SetObjectLayers(IReadOnlyList<ObjectLayer> layers)
    {
        Map = Map.With(Map.Tilesets, Map.Layers, layers, Map.Properties);
        Objects = AllObjects(layers);
    }

    internal void SetProperties(IReadOnlyDictionary<string, string> properties) => Map = Map.With(Map.Tilesets, Map.Layers, Map.ObjectLayers, properties);

    private int GidFor(TileRef tile, TilesetLibrary library)
    {
        var known = Map.Tilesets.FirstOrDefault(t => KeyOf(t) == tile.TilesetKey);
        if (known is not null)
            return known.FirstGid + tile.TileId;

        var tileset = library.Find(tile.TilesetKey) ?? throw new InvalidOperationException($"Tileset '{tile.TilesetKey}' no longer exists.");
        if (Map.Tilesets.Any(t => t.Name == tileset.Name))
            throw new InvalidOperationException($"This map already uses another tileset named '{tileset.Name}'. Give every tileset its own name.");

        var added = tileset with { FirstGid = Map.Tilesets.Select(t => t.NextGid).DefaultIfEmpty(1).Max() };
        SetTilesets([.. Map.Tilesets, added]);
        return added.FirstGid + tile.TileId;
    }

    private void ChangeObjects(Func<ObjectLayer, IEnumerable<MapObject>, IEnumerable<MapObject>> change)
    {
        var after = Map.ObjectLayers.Select(l => new ObjectLayer(l.Name, change(l, l.Objects).ToList())).ToList();
        Do(new ObjectsEdit(Map.ObjectLayers, after));
    }

    private void Do(IMapEdit edit)
    {
        edit.Apply(this);
        History.Add(edit);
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

    private static List<MapObject> AllObjects(IReadOnlyList<ObjectLayer> layers) => layers.SelectMany(l => l.Objects).ToList();

    private static IReadOnlyList<ObjectLayer> ObjectLayersOf(TileMap map) =>
        map.ObjectLayers.Count > 0 ? map.ObjectLayers : [new ObjectLayer(MapLayers.Objects, [])];
}
