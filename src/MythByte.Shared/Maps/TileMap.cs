using System.Text.Json.Nodes;

namespace MythByte.Shared.Maps;

public sealed class TileMap(
    int width,
    int height,
    int tileWidth,
    int tileHeight,
    IReadOnlyList<Tileset> tilesets,
    IReadOnlyList<TileLayer> layers,
    IReadOnlyDictionary<string, string> properties,
    IReadOnlyList<ObjectLayer>? objectLayers = null)
{
    public const string SpawnXProperty = "spawnX";
    public const string SpawnYProperty = "spawnY";

    public int Width { get; } = width;
    public int Height { get; } = height;
    public int TileWidth { get; } = tileWidth;
    public int TileHeight { get; } = tileHeight;
    public int PixelWidth => Width * TileWidth;
    public int PixelHeight => Height * TileHeight;
    public IReadOnlyList<Tileset> Tilesets { get; } = tilesets;
    public IReadOnlyList<TileLayer> Layers { get; } = layers;
    public IReadOnlyList<ObjectLayer> ObjectLayers { get; } = objectLayers ?? [];
    public IReadOnlyDictionary<string, string> Properties { get; } = properties;

    internal JsonObject? Source { get; init; }

    public (int X, int Y) Spawn => (IntProperty(SpawnXProperty), IntProperty(SpawnYProperty));

    public TileLayer? Layer(string name) => Layers.FirstOrDefault(l => l.Name == name);

    public bool IsInside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    public bool IsBlocked(int x, int y) => !IsInside(x, y) || (Layer(MapLayers.Collision)?.GidAt(x, y) ?? 0) != 0;

    public bool IsEncounterTile(int x, int y) => IsInside(x, y) && (Layer(MapLayers.Encounter)?.GidAt(x, y) ?? 0) != 0;

    public Tileset? TilesetFor(int gid) => OwnerOf(gid) is { } tileset && tileset.Contains(gid) ? tileset : null;

    public Tileset? OwnerOf(int gid) => gid <= 0 ? null : Tilesets.Where(t => t.FirstGid <= gid).MaxBy(t => t.FirstGid);

    public TileMap With(
        IReadOnlyList<Tileset> newTilesets,
        IReadOnlyList<TileLayer> newLayers,
        IReadOnlyList<ObjectLayer> newObjectLayers,
        IReadOnlyDictionary<string, string> newProperties) =>
        new(Width, Height, TileWidth, TileHeight, newTilesets, newLayers, newProperties, newObjectLayers) { Source = Source };

    private int IntProperty(string name) => Properties.TryGetValue(name, out var value) && int.TryParse(value, out var number) ? number : 0;
}
