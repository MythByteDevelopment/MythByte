namespace MythByte.Application.World.History;

public sealed record HistoryTiles(IReadOnlyList<HistoryTile> Tiles, IReadOnlyList<int> Runs)
{
    private const int Empty = -1;

    public static string? Write(IReadOnlyList<HistoryTile?> cells)
    {
        var tiles = new List<HistoryTile>();
        var runs = new List<int>();
        foreach (var cell in cells)
        {
            var tile = Empty;
            if (cell is not null)
            {
                tile = tiles.IndexOf(cell);
                if (tile < 0)
                {
                    tile = tiles.Count;
                    tiles.Add(cell);
                }
            }

            if (runs.Count > 0 && runs[^1] == tile)
                runs[^2]++;
            else
                runs.AddRange([1, tile]);
        }

        return tiles.Count == 0 ? null : HistoryJson.Write(new HistoryTiles(tiles, runs));
    }

    public static HistoryTile?[] Read(string? json, int length)
    {
        var cells = new HistoryTile?[length];
        if (json is null)
            return cells;

        var value = HistoryJson.Read<HistoryTiles>(json);
        var index = 0;
        for (var run = 0; run < value.Runs.Count; run += 2)
        {
            for (var i = 0; i < value.Runs[run]; i++)
                cells[index++] = value.Runs[run + 1] == Empty ? null : value.Tiles[value.Runs[run + 1]];
        }

        return cells;
    }
}
