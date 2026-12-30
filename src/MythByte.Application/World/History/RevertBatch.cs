using System.Text.Json;
using MythByte.Domain.Enums;
using MythByte.Shared.World.Live;

namespace MythByte.Application.World.History;

public static class RevertBatch
{
    public static LiveBatch ToBatch(this RevertPlan plan, int mapWidth)
    {
        var tilesets = new List<LiveTileset>();
        var tilesetIndexes = new Dictionary<(string?, string), int>();
        var tiles = new List<LiveTile>();
        var tileIndexes = new Dictionary<HistoryTile, int>();
        var tileEdits = plan.Values
            .Where(v => v.Kind == WorldEditKind.Tile)
            .GroupBy(v => v.Name)
            .Select(g => new LiveTileEdit(g.Key, RunsOf(g.Select(v => (v.Y * mapWidth + v.X, IndexOf((HistoryTile?)v.Value)))), true))
            .ToList();
        var objectEdits = plan.Values
            .Where(v => v.Kind == WorldEditKind.Object)
            .Select(v => ObjectEdit(v.Number, v.Name, (string?)v.Value))
            .ToList();

        return new LiveBatch
        {
            TileEdits = tileEdits,
            ObjectEdits = objectEdits,
            PropertyEdits = plan.Values.Where(v => v.Kind == WorldEditKind.Property).Select(v => new LivePropertyEdit(v.Name, (string?)v.Value, true)).ToList(),
            NodeEdits = plan.Values.Where(v => v.Kind == WorldEditKind.Node).Select(v => new LiveNodeEdit(v.Name, ElementOf(v.Value), true)).ToList(),
            FieldEdits = plan.Values.Where(v => v.Kind == WorldEditKind.Field).Select(v => new LiveFieldEdit(v.Name, ElementOf(v.Value), true)).ToList(),
            Tilesets = tilesets,
            Tiles = tiles
        };

        LiveObjectEdit ObjectEdit(int id, string layer, string? json)
        {
            if (json is null)
                return new LiveObjectEdit(id, layer, null, true);

            var value = HistoryJson.Read<HistoryObject>(json);
            var sent = new LiveObject(value.Type ?? string.Empty, value.Name ?? string.Empty, value.X, value.Y, value.Width, value.Height, value.Properties, IndexOf(value.Tile));

            return new LiveObjectEdit(id, value.Layer, sent, true);
        }

        int IndexOf(HistoryTile? tile)
        {
            if (tile is null)
                return LiveTileEdit.Empty;

            if (tileIndexes.TryGetValue(tile, out var index))
                return index;

            if (!tilesetIndexes.TryGetValue((tile.Source, tile.Tileset), out var tileset))
            {
                tilesetIndexes[(tile.Source, tile.Tileset)] = tileset = tilesets.Count;
                tilesets.Add(new LiveTileset(tile.Source, tile.Tileset, Math.Max(tile.TileCount, tile.Id + 1)));
            }

            tileIndexes[tile] = index = tiles.Count;
            tiles.Add(new LiveTile(tileset, tile.Id, tile.Name, tile.Flip));
            return index;
        }
    }

    private static JsonElement? ElementOf(object? json) => json is string text ? JsonSerializer.Deserialize<JsonElement>(text) : null;

    private static List<int> RunsOf(IEnumerable<(int Index, int Tile)> cells)
    {
        var runs = new List<int>();
        foreach (var (index, tile) in cells.OrderBy(c => c.Index))
        {
            if (runs.Count > 0 && runs[^3] + runs[^2] == index && runs[^1] == tile)
                runs[^2]++;
            else
                runs.AddRange([index, 1, tile]);
        }

        return runs;
    }
}
