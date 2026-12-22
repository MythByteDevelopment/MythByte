using Microsoft.Xna.Framework;
using MythByte.Client.Rendering;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Editing;
using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Ui;

public class PalettePanel(EditorSession session, TilesetLibrary tilesets)
{
    private const int MaxTileSize = 128;
    private const int LabelHeight = 22;
    private const int TabHeight = 26;

    private readonly ScrollState _tileScroll = new();
    private string? _tilesetKey;
    private Point? _selectionStart;
    private Point _selectionEnd;

    public Tileset? Selected => tilesets.Tilesets.FirstOrDefault(t => t.Tileset.SourcePath == _tilesetKey)?.Tileset ?? tilesets.Tilesets.FirstOrDefault()?.Tileset;

    public void Select(Tileset tileset)
    {
        _tilesetKey = tileset.SourcePath;
        _selectionStart = null;
    }

    public void Update(UiContext ui, Rectangle area)
    {
        ui.Panel(area);
        if (Selected is not { } selected)
        {
            ui.Label("No tilesets in Content/Tilesets.", area.X + 10, area.Y + 12);
            return;
        }

        var tabs = Tabs(selected, area);
        var tabsTop = tabs.Count == 0 ? area.Bottom : tabs[0].Area.Y;
        var hovered = DrawTiles(ui, new Rectangle(area.X + 6, area.Y + 30, area.Width - 12, tabsTop - area.Y - 34), selected);
        ui.Label(hovered ?? BrushText(selected), area.X + 8, area.Y + 9, maxWidth: area.Width - 16);

        foreach (var tab in tabs)
        {
            if (ui.Button(tab.Label, tab.Area, tab.Tileset.SourcePath == selected.SourcePath))
                Select(tab.Tileset);
        }
    }

    private List<(string Label, Tileset Tileset, Rectangle Area)> Tabs(Tileset selected, Rectangle area)
    {
        var folder = tilesets.Tilesets.First(t => t.Tileset.SourcePath == selected.SourcePath).Folder;
        var siblings = tilesets.Tilesets.Where(t => t.Folder == folder).Select(t => t.Tileset).ToList();
        var shortest = siblings.MinBy(t => t.Name.Length)!.Name;
        var tabs = new List<(string Label, Tileset Tileset, Rectangle Area)>();
        var x = area.X + 1;
        var row = 0;

        foreach (var tileset in siblings)
        {
            var label = tileset.Name.StartsWith(shortest + "_", StringComparison.Ordinal) ? tileset.Name[(shortest.Length + 1)..] : tileset.Name;
            var width = Math.Min(area.Width - 2, PixelFont.MeasureWidth(label, UiContext.TextScale) + 16);
            if (x + width > area.Right)
            {
                x = area.X + 1;
                row++;
            }

            tabs.Add((label, tileset, new Rectangle(x, row * TabHeight, width, TabHeight - 2)));
            x += width + 2;
        }

        var top = area.Bottom - (row + 1) * TabHeight;
        return tabs.Select(t => (t.Label, t.Tileset, new Rectangle(t.Area.X, top + t.Area.Y, t.Area.Width, t.Area.Height))).ToList();
    }

    private string BrushText(Tileset selected) => session.Brush switch
    {
        null => selected.Name,
        { Cells.Count: 1 } brush => session.NameOf(brush.Cells[0].Tile),
        { } brush => $"Stamp {brush.Width} x {brush.Height} {brush.Name}"
    };

    private string? DrawTiles(UiContext ui, Rectangle area, Tileset tileset)
    {
        var cellWidth = Math.Min(MaxTileSize, (area.Width - 6) / tileset.Columns);
        var tileHeight = Math.Max(1, cellWidth * tileset.TileHeight / tileset.TileWidth);
        if (tileHeight + LabelHeight > area.Height)
        {
            tileHeight = Math.Max(1, area.Height - LabelHeight);
            cellWidth = Math.Min(cellWidth, Math.Max(1, tileHeight * tileset.TileWidth / tileset.TileHeight));
        }

        var rowHeight = tileHeight + LabelHeight;
        var rowCount = (tileset.TileCount + tileset.Columns - 1) / tileset.Columns;
        string? hovered = null;
        Point? hoveredTile = null;

        foreach (var (row, rowArea) in _tileScroll.Rows(ui, area, rowCount, rowHeight, 1))
        {
            for (var column = 0; column < tileset.Columns && row * tileset.Columns + column < tileset.TileCount; column++)
            {
                var id = row * tileset.Columns + column;
                var cell = new Rectangle(area.X + column * cellWidth, rowArea.Y, cellWidth, rowHeight);
                var image = new Rectangle(cell.X + 1, cell.Y + 1, cellWidth - 2, tileHeight - 2);
                var (sourceX, sourceY) = tileset.SourceOf(tileset.FirstGid + id);
                ui.Canvas.Fill(image, Palette.Iron);
                ui.Canvas.Sprite(tileset.ImagePath, new Rectangle(sourceX, sourceY, tileset.TileWidth, tileset.TileHeight), image);

                var name = tileset.TileNames?.GetValueOrDefault(id) ?? id.ToString();
                DrawTileName(ui, name, new Rectangle(cell.X + 1, cell.Y + tileHeight, cellWidth - 3, LabelHeight));

                if (IsSelected(tileset, column, row))
                    ui.Outline(image, 2, Palette.Parchment);

                if (!ui.IsOver(cell))
                    continue;

                hovered = name;
                hoveredTile = new Point(column, row);
                ui.Outline(image, 1, Palette.Parchment);
            }
        }

        UpdateSelection(ui, tileset, hoveredTile);
        return hovered;
    }

    private static void DrawTileName(UiContext ui, string name, Rectangle area)
    {
        var fits = UiContext.CharactersIn(area.Width, 1);
        if (fits == 0)
            return;

        ui.Label(name[..Math.Min(fits, name.Length)], area.X, area.Y + 2, Palette.Parchment, scale: 1);
        if (name.Length > fits)
            ui.Label(name[fits..], area.X, area.Y + 12, Palette.Parchment, area.Width, 1);
    }

    private void UpdateSelection(UiContext ui, Tileset tileset, Point? hovered)
    {
        if (hovered is { } tile)
        {
            if (ui.Mouse.LeftPressed)
                _selectionStart = tile;
            if (ui.Mouse.LeftDown && _selectionStart is not null)
                _selectionEnd = tile;
        }

        if (!ui.Enabled || !ui.Mouse.LeftReleased || _selectionStart is not { } start)
            return;

        _selectionStart = null;
        session.Brush = StampFactory.FromPalette(tileset, start, _selectionEnd);

        if (session.PaintsMarkers)
            session.SelectLayer(MapLayers.Ground);
        if (session.Tool is not (EditorTool.Paint or EditorTool.Rectangle or EditorTool.Fill))
            session.Tool = EditorTool.Paint;
    }

    private bool IsSelected(Tileset tileset, int column, int row)
    {
        if (_selectionStart is { } start)
            return StampFactory.Between(start, _selectionEnd).Contains(column, row);

        var tile = new TileRef(MapDocument.KeyOf(tileset), row * tileset.Columns + column);
        return session.Brush?.Cells.Any(c => c.Tile == tile) ?? false;
    }
}
