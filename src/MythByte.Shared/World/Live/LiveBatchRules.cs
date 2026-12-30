using System.Text.Json;
using MythByte.Shared.Maps;
using MythByte.Shared.Validation;

namespace MythByte.Shared.World.Live;

public static class LiveBatchRules
{
    public const int MaxCells = 10_000;
    public const int MaxObjects = 50;

    private const int MaxTiles = MaxCells + MaxObjects;
    private const int MaxTilesets = 200;
    private const int MaxTileId = 1_000_000;
    private const int MaxProperties = 100;
    private const int MaxNodes = 200;
    private const uint FlipMask = 0xF0000000;

    public static bool IsValid(LiveBatch? batch) =>
        batch is not null
        && batch.Number > 0
        && batch.Tilesets.Count <= MaxTilesets && batch.Tilesets.All(IsValid)
        && batch.Tiles.Count <= MaxTiles && batch.Tiles.All(t => IsValid(t, batch))
        && batch.TileEdits.Sum(e => (long)e.Runs.Count) <= (long)MaxCells * LiveTileEdit.RunLength && batch.TileEdits.All(e => IsValid(e, batch))
        && batch.ObjectEdits.Count <= MaxObjects && batch.ObjectEdits.All(e => IsValid(e, batch))
        && batch.PropertyEdits.Count <= MaxProperties && batch.PropertyEdits.All(e => IsName(e.Name) && !IsReserved(e.Name) && IsText(e.Value))
        && batch.NodeEdits.Count <= MaxNodes && batch.NodeEdits.All(e => IsName(e.Id) && e.Node is null or { ValueKind: JsonValueKind.Object })
        && batch.FieldEdits.Count <= MaxNodes && batch.FieldEdits.All(e => IsName(e.Name));

    public static bool IsReserved(string property) =>
        property.StartsWith(TileNames.PropertyPrefix, StringComparison.Ordinal) || property.StartsWith(OlderTileset.PropertyPrefix, StringComparison.Ordinal);

    private static bool IsValid(LiveTileset tileset) =>
        IsName(tileset.Name) && tileset.TileCount is > 0 and <= MaxTileId && (tileset.Source is null || IsTilesetPath(tileset.Source));

    private static bool IsTilesetPath(string source) =>
        source.Length is > 0 and <= FieldLimits.LivePathMaxLength
        && source.EndsWith(TiledTilesetWriter.Extension, StringComparison.OrdinalIgnoreCase)
        && !source.Contains('\\') && !source.Contains(':') && !source.StartsWith('/');

    private static bool IsValid(LiveTile tile, LiveBatch batch) =>
        tile.Tileset >= 0 && tile.Tileset < batch.Tilesets.Count
        && tile.Id is >= 0 and < MaxTileId
        && (tile.Name is null || (IsName(tile.Name) && !tile.Name.Contains(';') && !tile.Name.Contains('=')))
        && (tile.Flip & ~FlipMask) == 0;

    private static bool IsValid(LiveTileEdit edit, LiveBatch batch)
    {
        if (!IsName(edit.Layer) || edit.Runs.Count % LiveTileEdit.RunLength != 0)
            return false;

        for (var i = 0; i < edit.Runs.Count; i += LiveTileEdit.RunLength)
        {
            if (edit.Runs[i] < 0 || edit.Runs[i + 1] < 1 || !IsTile(edit.Runs[i + 2], batch))
                return false;
        }

        return true;
    }

    private static bool IsValid(LiveObjectEdit edit, LiveBatch batch) =>
        edit.Id > 0 && IsName(edit.Layer)
        && (edit.Object is not { } value
            || (IsText(value.Type) && IsText(value.Name) && IsTile(value.Tile, batch)
                && double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Width) && double.IsFinite(value.Height)
                && value.Properties.Count <= MaxProperties && value.Properties.All(p => IsName(p.Key) && IsText(p.Value))));

    private static bool IsTile(int tile, LiveBatch batch) => tile >= LiveTileEdit.Empty && tile < batch.Tiles.Count;

    private static bool IsName(string? name) => name is { Length: > 0 and <= FieldLimits.LiveNameMaxLength } && !string.IsNullOrWhiteSpace(name);

    private static bool IsText(string? text) => text is not { Length: > FieldLimits.LiveTextMaxLength };
}
