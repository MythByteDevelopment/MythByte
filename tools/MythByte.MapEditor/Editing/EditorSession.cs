using Microsoft.Extensions.Options;
using Microsoft.Xna.Framework;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Options;
using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Editing;

public class EditorSession(MapLibrary maps, TilesetLibrary tilesets, SpriteLibrary sprites, StampLibrary stamps, IOptions<MapEditorOptions> options)
{
    public static readonly IReadOnlyList<string> PaintLayers = [MapLayers.Ground, MapLayers.Decoration, MapLayers.Collision, MapLayers.Encounter];

    private Point _strokeOrigin;
    private Point _strokeLast;
    private bool _strokeErases;

    public MapDocument? Document { get; private set; }
    public EditorTool Tool { get; set; } = EditorTool.Paint;
    public string ActiveLayer { get; private set; } = MapLayers.Ground;
    public Stamp? Brush { get; set; }
    public bool ShowCollision { get; set; } = true;
    public bool ShowEncounter { get; set; } = true;
    public bool ShowGrid { get; set; } = true;
    public string ObjectType { get; set; } = MapObjectTypes.Npc;
    public string? ObjectSprite { get; set; }
    public int? SelectedObjectId { get; set; }
    public string Status { get; private set; } = "Create a new map or open one.";
    public bool StatusIsError { get; private set; }

    public bool PaintsMarkers => ActiveLayer is MapLayers.Collision or MapLayers.Encounter;
    public MapObject? SelectedObject => Document?.Objects.FirstOrDefault(o => o.Id == SelectedObjectId);
    public string MapName => Document is null ? string.Empty : maps.NameOf(Document.Path);

    public void Report(string message, bool isError = false)
    {
        Status = message;
        StatusIsError = isError;
    }

    public bool Try(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Report(exception.Message, true);
            return false;
        }
    }

    public void LoadContent()
    {
        tilesets.Refresh();
        sprites.Refresh();

        if (tilesets.Problems.Count > 0)
            Report(string.Join(" ", tilesets.Problems), true);
    }

    public void NewMap(string name, int width, int height)
    {
        Show(MapDocument.Create(maps.PathForNew(name, width, height), width, height, options.Value.UndoSteps));
        Report($"New map '{name}' ({width} x {height}). Save to write the file.");
    }

    public void OpenMap(string name)
    {
        Show(MapDocument.Open(maps.PathOf(name), options.Value.UndoSteps));
        var missing = Document!.MissingTiles.Count;
        Report(missing == 0 ? $"Opened '{name}'." : $"Opened '{name}': {missing} tiles use a name that no longer exists.", missing > 0);
    }

    public void Save()
    {
        if (Document is null)
            return;

        EndStroke();
        Document.Save();
        Report($"Saved '{MapName}'.");
    }

    public void Refresh()
    {
        if (Document is { IsDirty: true })
            throw new InvalidOperationException("Save the map before refreshing the tilesets.");

        Brush = null;
        LoadContent();
        var failed = StatusIsError && tilesets.Problems.Count > 0;

        if (Document is not null)
            OpenMap(MapName);

        if (!failed && Document is not { MissingTiles.Count: > 0 })
            Report("Tilesets, sprites and map reloaded.");
        else if (failed)
            Report(string.Join(" ", tilesets.Problems), true);
    }

    public void SelectLayer(string layer)
    {
        ActiveLayer = layer;
        if (layer == MapLayers.Collision)
            ShowCollision = true;
        if (layer == MapLayers.Encounter)
            ShowEncounter = true;
        if (Tool is EditorTool.Objects or EditorTool.Spawn)
            Tool = EditorTool.Paint;
    }

    public Stamp? CurrentBrush() =>
        PaintsMarkers ? new Stamp(string.Empty, 1, 1, [new StampCell(0, 0, tilesets.Marker(ActiveLayer))]) : Brush;

    public void BeginStroke(Point cell, bool erase)
    {
        if (Document is null || Document.IsStroking)
            return;

        if (!erase && CurrentBrush() is null)
        {
            Report("Choose a tile in the palette first.", true);
            return;
        }

        _strokeOrigin = cell;
        _strokeLast = cell;
        _strokeErases = erase;
        Document.BeginStroke();

        try
        {
            Draw(cell);
        }
        catch (InvalidOperationException)
        {
            Document.EndStroke();
            throw;
        }
    }

    public void ContinueStroke(Point cell)
    {
        if (Document is not { IsStroking: true } || cell == _strokeLast)
            return;

        foreach (var step in Grid.Line(_strokeLast, cell).Skip(1))
            Draw(step);

        _strokeLast = cell;
    }

    public void EndStroke() => Document?.EndStroke();

    public void Fill(Point cell)
    {
        if (Document is null || !Document.Map.IsInside(cell.X, cell.Y))
            return;

        if (CurrentBrush() is not { } brush)
        {
            Report("Choose a tile in the palette first.", true);
            return;
        }

        var cells = Grid.Flood(cell, Document.Map.Width, Document.Map.Height, (x, y) => Document.GidAt(ActiveLayer, x, y));
        PaintPattern(brush, cell, cells);
    }

    public void FillRectangle(Point from, Point to)
    {
        if (Document is null)
            return;

        if (CurrentBrush() is not { } brush)
        {
            Report("Choose a tile in the palette first.", true);
            return;
        }

        var map = Document.Map;
        var area = Rectangle.Intersect(StampFactory.Between(from, to), new Rectangle(0, 0, map.Width, map.Height));
        var cells = Enumerable.Range(area.Y, area.Height).SelectMany(y => Enumerable.Range(area.X, area.Width).Select(x => new Point(x, y)));
        PaintPattern(brush, StampFactory.Between(from, to).Location, cells);
    }

    public void PickArea(Point from, Point to)
    {
        if (from == to)
            Pick(from);
        else
            SelectStamp(from, to);
    }

    public void Pick(Point cell)
    {
        if (Document is null)
            return;

        var layer = PaintsMarkers || Document.TileAt(ActiveLayer, cell.X, cell.Y) is not null
            ? ActiveLayer
            : PaintLayers.Take(2).Reverse().FirstOrDefault(l => Document.TileAt(l, cell.X, cell.Y) is not null);

        if (layer is null || Document.TileAt(layer, cell.X, cell.Y) is not { } tile)
        {
            Report("There is no tile to pick here.", true);
            return;
        }

        if (!PaintsMarkers)
        {
            ActiveLayer = layer;
            Brush = new Stamp(string.Empty, 1, 1, [new StampCell(0, 0, tile)]);
        }

        LeavePickTool();
        Report($"Picked '{NameOf(tile)}' from {layer}.");
    }

    public void SelectStamp(Point from, Point to)
    {
        if (Document is null)
            return;

        var stamp = StampFactory.FromMap(Document, ActiveLayer, from, to);
        if (stamp.Cells.Count == 0)
        {
            Report($"There are no {ActiveLayer} tiles in this selection.", true);
            return;
        }

        if (PaintsMarkers)
        {
            Report("Stamps are made from Ground or Decoration tiles.", true);
            return;
        }

        Brush = stamp;
        LeavePickTool();
        Report($"Stamp of {stamp.Width} x {stamp.Height} ready to place.");
    }

    public void SaveStamp(string name)
    {
        if (Brush is null)
            throw new InvalidOperationException("Select tiles for the stamp first.");

        stamps.Save(Brush with { Name = name.Trim() });
        Report($"Stamp '{name.Trim()}' saved.");
    }

    public MapObject? ObjectAt(Point world) =>
        Document?.Objects.LastOrDefault(o => world.X >= o.X && world.Y >= TopOf(o) && world.X < o.X + Math.Max(1, o.Width) && world.Y < TopOf(o) + Math.Max(1, o.Height));

    public static double TopOf(MapObject mapObject) => mapObject.Gid > 0 ? mapObject.Y - mapObject.Height : mapObject.Y;

    public void PlaceObject(Point cell)
    {
        if (Document is null || !Document.Map.IsInside(cell.X, cell.Y))
            return;

        var map = Document.Map;
        var width = map.TileWidth;
        var height = map.TileHeight;
        var properties = new Dictionary<string, string>(MapObjectTypes.DefaultProperties(ObjectType));

        if (ObjectType == MapObjectTypes.Sprite)
        {
            var sprite = sprites.Find(ObjectSprite) ?? throw new InvalidOperationException(sprites.Sprites.Count == 0 ? "There are no sprites in Content/Sprites yet." : "Choose a sprite first.");
            width = sprite.Width;
            height = sprite.Height;
            properties[MapObjectTypes.SpriteProperty] = sprite.Key;
        }

        SelectedObjectId = Document.AddObject(ObjectType, cell.X * map.TileWidth, cell.Y * map.TileHeight, width, height, properties).Id;
        Report($"Placed {ObjectType} at ({cell.X}, {cell.Y}).");
    }

    public void MoveSelectedObject(int cellsX, int cellsY)
    {
        if (Document is null || SelectedObject is not { } selected || (cellsX == 0 && cellsY == 0))
            return;

        var map = Document.Map;
        Document.UpdateObject(selected with
        {
            X = Math.Clamp(selected.X + cellsX * map.TileWidth, 0, map.PixelWidth - 1),
            Y = Math.Clamp(selected.Y + cellsY * map.TileHeight, 0, map.PixelHeight)
        });
    }

    public void UpdateSelectedObject(Func<MapObject, MapObject> change)
    {
        if (Document is null || SelectedObject is not { } selected)
            return;

        var changed = change(selected);
        if (changed != selected)
            Document.UpdateObject(changed);
    }

    public void DeleteSelectedObject()
    {
        if (Document is null || SelectedObject is not { } selected)
            return;

        Document.DeleteObject(selected.Id);
        SelectedObjectId = null;
        Report($"Deleted {selected.Type}.");
    }

    public string NameOf(TileRef tile)
    {
        var tileset = Document?.Map.Tilesets.FirstOrDefault(t => MapDocument.KeyOf(t) == tile.TilesetKey) ?? tilesets.Find(tile.TilesetKey);
        return tileset?.TileNames?.GetValueOrDefault(tile.TileId) ?? $"{tileset?.Name} {tile.TileId}";
    }

    private void LeavePickTool()
    {
        if (Tool is EditorTool.Pick or EditorTool.Erase)
            Tool = EditorTool.Paint;
    }

    private void PaintPattern(Stamp brush, Point origin, IEnumerable<Point> cells)
    {
        var pattern = brush.Cells.ToDictionary(c => (c.X, c.Y), c => c.Tile);

        Document!.BeginStroke();
        try
        {
            foreach (var cell in cells)
            {
                if (pattern.TryGetValue((Grid.Modulo(cell.X - origin.X, brush.Width), Grid.Modulo(cell.Y - origin.Y, brush.Height)), out var tile))
                    Document.SetTile(ActiveLayer, cell.X, cell.Y, tile, tilesets);
            }
        }
        finally
        {
            Document.EndStroke();
        }
    }

    private void Show(MapDocument document)
    {
        Document = document;
        SelectedObjectId = null;
    }

    private void Draw(Point cell)
    {
        if (Document is null)
            return;

        if (_strokeErases)
        {
            Document.SetTile(ActiveLayer, cell.X, cell.Y, null, tilesets);
            return;
        }

        if (CurrentBrush() is not { } brush)
            return;

        var anchor = Grid.Snap(cell, _strokeOrigin, brush.Width, brush.Height);
        foreach (var stampCell in brush.Cells)
            Document.SetTile(ActiveLayer, anchor.X + stampCell.X, anchor.Y + stampCell.Y, stampCell.Tile, tilesets);
    }
}
