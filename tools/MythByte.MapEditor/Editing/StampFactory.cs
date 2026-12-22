using Microsoft.Xna.Framework;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Editing;

public static class StampFactory
{
    public static Stamp FromPalette(Tileset tileset, Point from, Point to)
    {
        var area = Between(from, to);
        var cellsWide = CellsFor(tileset.TileWidth);
        var cellsHigh = CellsFor(tileset.TileHeight);
        var cells = new List<StampCell>();

        for (var row = 0; row < area.Height; row++)
        {
            for (var column = 0; column < area.Width; column++)
            {
                var id = (area.Y + row) * tileset.Columns + area.X + column;
                if (area.X + column < tileset.Columns && id < tileset.TileCount)
                    cells.Add(new StampCell(column * cellsWide, (row + 1) * cellsHigh - 1, new TileRef(MapDocument.KeyOf(tileset), id)));
            }
        }

        return new Stamp(string.Empty, area.Width * cellsWide, area.Height * cellsHigh, cells);
    }

    public static Stamp FromMap(MapDocument document, string layer, Point from, Point to)
    {
        var area = Between(from, to);
        var cells = new List<StampCell>();

        for (var y = 0; y < area.Height; y++)
        {
            for (var x = 0; x < area.Width; x++)
            {
                if (document.TileAt(layer, area.X + x, area.Y + y) is { } tile)
                    cells.Add(new StampCell(x, y, tile));
            }
        }

        return new Stamp(string.Empty, area.Width, area.Height, cells);
    }

    public static Rectangle Between(Point a, Point b) =>
        new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X) + 1, Math.Abs(a.Y - b.Y) + 1);

    private static int CellsFor(int tileSize) => Math.Max(1, (tileSize + MapDocument.TileSize - 1) / MapDocument.TileSize);
}
