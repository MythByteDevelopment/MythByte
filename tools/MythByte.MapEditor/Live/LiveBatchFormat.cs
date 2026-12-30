using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.Shared.Maps;
using MythByte.Shared.World.Live;

namespace MythByte.MapEditor.Live;

public class LiveBatchFormat(ContentPaths paths)
{
    public LiveBatch Write(MapDocument document, IEnumerable<KeyValuePair<EditKey, PendingEdit>> edits)
    {
        var tilesets = new List<LiveTileset>();
        var tilesetIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
        var tiles = new List<LiveTile>();
        var tileIndexes = new Dictionary<PlacedTile, int>();
        var tileEdits = new List<LiveTileEdit>();
        var objectEdits = new List<LiveObjectEdit>();
        var propertyEdits = new List<LivePropertyEdit>();
        var cells = new Dictionary<(string Layer, bool IsUndo, int Change), List<(int Index, int Tile)>>();

        foreach (var (key, edit) in edits)
        {
            switch (key.Kind)
            {
                case EditKind.Tile:
                    if (!cells.TryGetValue((key.Name, edit.IsUndo, edit.Change), out var layer))
                        cells[(key.Name, edit.IsUndo, edit.Change)] = layer = [];
                    layer.Add((key.Id, IndexOf((PlacedTile?)edit.Value)));
                    break;
                case EditKind.Object:
                    var placed = (PlacedObject?)edit.Value;
                    var value = placed?.Object;
                    var sent = value is null ? null : new LiveObject(value.Type, value.Name, value.X, value.Y, value.Width, value.Height, value.Properties, IndexOf(placed!.Tile));
                    objectEdits.Add(new LiveObjectEdit(key.Id, placed?.Layer ?? MapLayers.Objects, sent, edit.IsUndo, edit.Change));
                    break;
                case EditKind.Property:
                    propertyEdits.Add(new LivePropertyEdit(key.Name, (string?)edit.Value, edit.IsUndo, edit.Change));
                    break;
            }
        }

        foreach (var ((layer, isUndo, change), list) in cells)
            tileEdits.Add(new LiveTileEdit(layer, RunsOf(list), isUndo, change));

        return new LiveBatch { Tilesets = tilesets, Tiles = tiles, TileEdits = tileEdits, ObjectEdits = objectEdits, PropertyEdits = propertyEdits };

        int IndexOf(PlacedTile? tile)
        {
            if (tile is null)
                return LiveTileEdit.Empty;

            if (tileIndexes.TryGetValue(tile, out var index))
                return index;

            if (!tilesetIndexes.TryGetValue(tile.TilesetKey, out var tilesetIndex))
            {
                var tileset = document.FindTileset(tile.TilesetKey)!;
                tilesetIndexes[tile.TilesetKey] = tilesetIndex = tilesets.Count;
                tilesets.Add(new LiveTileset(tileset.SourcePath is { } path ? Path.GetRelativePath(paths.Maps, path).Replace('\\', '/') : null, tileset.Name, tileset.TileCount));
            }

            tileIndexes[tile] = index = tiles.Count;
            tiles.Add(new LiveTile(tilesetIndex, tile.TileId, tile.Name, tile.Flip));
            return index;
        }
    }

    public IEnumerable<(EditKey Key, object? Value)> Read(MapDocument document, LiveBatch batch)
    {
        var keys = batch.Tilesets.Select(t => t.Source is null ? MapDocument.EmbeddedKey(t.Name) : Path.GetFullPath(Path.Combine(paths.Maps, t.Source))).ToList();
        var tiles = batch.Tiles.Select(t => new PlacedTile(keys[t.Tileset], t.Id, t.Name, t.Flip)).ToList();

        foreach (var edit in batch.TileEdits.Where(e => document.HasLayer(e.Layer)))
        {
            for (var run = 0; run < edit.Runs.Count; run += LiveTileEdit.RunLength)
            {
                var tile = edit.Runs[run + 2] == LiveTileEdit.Empty ? null : tiles[edit.Runs[run + 2]];
                for (var index = edit.Runs[run]; index < edit.Runs[run] + edit.Runs[run + 1]; index++)
                    yield return (EditKey.Tile(edit.Layer, index), tile);
            }
        }

        foreach (var edit in batch.ObjectEdits)
        {
            var value = edit.Object;
            yield return (EditKey.Object(edit.Id), value is null
                ? null
                : new PlacedObject(edit.Layer, new MapObject(edit.Id, value.Type, value.Name, value.X, value.Y, value.Width, value.Height, value.Properties), value.Tile == LiveTileEdit.Empty ? null : tiles[value.Tile]));
        }

        foreach (var edit in batch.PropertyEdits)
            yield return (EditKey.Property(edit.Name), edit.Value);
    }

    private static List<int> RunsOf(List<(int Index, int Tile)> cells)
    {
        cells.Sort((a, b) => a.Index.CompareTo(b.Index));
        var runs = new List<int>();
        foreach (var (index, tile) in cells)
        {
            if (runs.Count > 0 && runs[^3] + runs[^2] == index && runs[^1] == tile)
                runs[^2]++;
            else
                runs.AddRange([index, 1, tile]);
        }

        return runs;
    }
}
