using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Rendering;
using MythByte.Client.World;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.History;
using MythByte.MapEditor.Live;
using MythByte.MapEditor.Rendering;
using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Ui;

public class MapView(EditorSession session, LiveSession live, MapHistory history, SpriteLibrary sprites, Action editObject)
{
    private const float KeyPanSpeed = 900f;
    private const float WheelPan = 128f;
    private const float DoubleClickSeconds = 0.5f;
    private const int BarSize = 12;

    private readonly EditorCamera _camera = new();
    private MapDocument? _shown;
    private bool _panning;
    private Point? _selectionStart;
    private Point? _dragStart;
    private Point _cell;
    private Point _lastClick;
    private float _sinceClick = float.MaxValue;
    private Rectangle _area;
    private bool _selectionPicks;
    private bool _draggingHorizontalBar;
    private bool _draggingVerticalBar;

    public float Zoom => _camera.Zoom;
    public Point? HoveredCell { get; private set; }

    public Point ScreenOf(Point cell, Rectangle area) =>
        area.Location + ((new Vector2(cell.X + 0.5f, cell.Y + 0.5f) * MapDocument.TileSize - _camera.TopLeft) * _camera.Zoom).ToPoint();

    public void ZoomBy(int steps) => _camera.ZoomAt(new Point(_area.Width / 2, _area.Height / 2), steps);

    public void ShowActualSize() => _camera.ShowActualSize(new Point(_area.Width / 2, _area.Height / 2));

    public void Update(UiContext ui, Rectangle fullArea, float elapsedSeconds)
    {
        var area = Inner(fullArea);
        _area = area;
        _sinceClick += elapsedSeconds;

        if (session.Document is not { } document)
        {
            _shown = null;
            HoveredCell = null;
            return;
        }

        if (!ReferenceEquals(_shown, document))
        {
            if (_shown?.Name != document.Name)
                _camera.MoveTo(new Vector2(float.MinValue));
            _shown = document;
            _selectionStart = null;
            _dragStart = null;
        }

        UpdateScrollBars(ui, fullArea, document.Map);
        UpdateCamera(ui, area, document.Map, elapsedSeconds);
        var world = _camera.ToWorld(ui.Mouse.Position - area.Location);
        _cell = new Point(Grid.FloorDiv(world.X, document.Map.TileWidth), Grid.FloorDiv(world.Y, document.Map.TileHeight));
        HoveredCell = ui.IsOver(area) && document.Map.IsInside(_cell.X, _cell.Y) ? _cell : null;

        if (!_panning)
            session.Try(() => UpdateTool(ui, ui.IsOver(area), world));

        if (document.IsStroking && ((!ui.Mouse.LeftDown && !ui.Mouse.RightDown) || !ui.Enabled))
            session.EndStroke();
    }

    public void Draw(ICanvas target, Rectangle fullArea)
    {
        var area = Inner(fullArea);
        target.Fill(fullArea, Theme.Background);
        if (session.Document is not { } document)
            return;

        var canvas = new ViewportCanvas(target, area, _camera.Zoom);
        var camera = new Point((int)MathF.Floor(_camera.TopLeft.X), (int)MathF.Floor(_camera.TopLeft.Y));
        var map = document.Map;
        var line = Math.Max(1, (int)MathF.Ceiling(1 / _camera.Zoom));

        canvas.Fill(new Rectangle(-camera.X, -camera.Y, map.PixelWidth, map.PixelHeight), Theme.Panel);
        MapRenderer.Draw(canvas, map, camera);

        if (session.ShowEncounter)
            DrawOverlay(canvas, map, camera, MapLayers.Encounter, Theme.Encounter);
        if (session.ShowCollision)
            DrawOverlay(canvas, map, camera, MapLayers.Collision, Theme.Collision);
        if (history is { ShowBlame: true, Blame: { } blame })
            DrawBlame(canvas, map, camera, blame);
        if (session.ShowGrid)
            DrawGrid(canvas, map, camera, line);

        DrawObjects(canvas, document, camera, line);
        if (history is { ShowBlame: true, Blame: { } objectBlame })
            DrawObjectBlame(canvas, document, camera, objectBlame);
        DrawMissing(canvas, document, camera, line);
        DrawHistory(canvas, document, camera, line);
        DrawSpawn(canvas, map, camera, line);
        DrawPeople(canvas, map, camera, line);
        DrawCursor(canvas, document, camera, line);
        Outline(canvas, new Rectangle(-camera.X, -camera.Y, map.PixelWidth, map.PixelHeight), line * 2, Theme.Border);
        DrawScrollBars(target, fullArea, map);
    }

    private void UpdateCamera(UiContext ui, Rectangle area, TileMap map, float elapsedSeconds)
    {
        var spaceDown = ui.Enabled && !ui.HasFocus && ui.Keyboard.IsKeyDown(Keys.Space);
        var dragging = ui.Enabled && (ui.Mouse.MiddleDown || (spaceDown && ui.Mouse.LeftDown));
        _panning = dragging && !session.Document!.IsStroking && (_panning || ui.IsOver(area));

        if (_panning)
            _camera.Pan(-ui.Mouse.Movement.X, -ui.Mouse.Movement.Y);

        if (ui.Enabled && !ui.HasFocus && !ui.Keyboard.IsKeyDown(Keys.LeftControl))
        {
            var distance = KeyPanSpeed * elapsedSeconds;
            _camera.Pan(
                (ui.Keyboard.IsKeyDown(Keys.Right) ? distance : 0) - (ui.Keyboard.IsKeyDown(Keys.Left) ? distance : 0),
                (ui.Keyboard.IsKeyDown(Keys.Down) ? distance : 0) - (ui.Keyboard.IsKeyDown(Keys.Up) ? distance : 0));
        }

        if (ui.WheelOver(area) is var steps && steps != 0)
            Scroll(ui, area, steps);

        _camera.KeepInReach(new Point(map.PixelWidth, map.PixelHeight), area.Size);
    }

    private void UpdateTool(UiContext ui, bool over, Point world)
    {
        if (!ui.Enabled)
        {
            _selectionStart = null;
            _dragStart = null;
            return;
        }

        if (session.Document!.IsStroking)
        {
            session.ContinueStroke(_cell);
            return;
        }

        var pressed = over && ui.Mouse.LeftPressed;
        if (session.Tool is not (EditorTool.Objects or EditorTool.Spawn) && UpdateSelection(ui, over, world))
            return;

        switch (session.Tool)
        {
            case EditorTool.Paint when pressed:
                session.BeginStroke(_cell, false);
                break;
            case EditorTool.Erase when pressed:
                session.BeginStroke(_cell, true);
                break;
            case EditorTool.Fill when pressed:
                session.Fill(_cell);
                break;
            case EditorTool.Spawn when pressed:
                session.Document.SetSpawn(_cell.X, _cell.Y);
                break;
            case EditorTool.Objects:
                UpdateObjects(ui, pressed, world);
                break;
        }
    }

    private bool UpdateSelection(UiContext ui, bool over, Point world)
    {
        var showsHistory = session.Tool == EditorTool.History;
        if (showsHistory && history.Preview is not null)
        {
            _selectionStart = null;
            return true;
        }

        var picks = !showsHistory && (ui.Mouse.RightPressed || (session.Tool == EditorTool.Pick && ui.Mouse.LeftPressed));
        var draws = (showsHistory || session.Tool == EditorTool.Rectangle) && ui.Mouse.LeftPressed;

        if (over && _selectionStart is null && (picks || draws))
        {
            _selectionStart = _cell;
            _selectionPicks = picks;
        }

        if (_selectionStart is not { } start)
            return false;

        if (ui.Mouse.LeftDown || ui.Mouse.RightDown)
            return true;

        _selectionStart = null;
        if (_selectionPicks)
            session.PickArea(start, _cell);
        else if (showsHistory && start == _cell)
            history.ShowCell(_cell, session.ObjectAt(world)?.Id);
        else if (showsHistory)
            history.FilterArea(StampFactory.Between(start, _cell));
        else
            session.FillRectangle(start, _cell);

        return true;
    }

    private bool IsDoubleClick()
    {
        var isDouble = _sinceClick <= DoubleClickSeconds && _lastClick == _cell;
        _lastClick = _cell;
        _sinceClick = isDouble ? float.MaxValue : 0;
        return isDouble;
    }

    private void Scroll(UiContext ui, Rectangle area, int steps)
    {
        if (ui.Keyboard.IsKeyDown(Keys.LeftControl) || ui.Keyboard.IsKeyDown(Keys.RightControl))
            _camera.ZoomAt(ui.Mouse.Position - area.Location, steps);
        else if (ui.Keyboard.IsKeyDown(Keys.LeftShift) || ui.Keyboard.IsKeyDown(Keys.RightShift))
            _camera.Pan(-steps * WheelPan, 0);
        else
            _camera.Pan(0, -steps * WheelPan);
    }

    private void UpdateScrollBars(UiContext ui, Rectangle fullArea, TileMap map)
    {
        var (horizontal, vertical) = Bars(fullArea);
        if (ui.Clicked(horizontal))
            _draggingHorizontalBar = true;
        if (ui.Clicked(vertical))
            _draggingVerticalBar = true;

        if (!ui.Enabled || !ui.Mouse.LeftDown)
        {
            _draggingHorizontalBar = false;
            _draggingVerticalBar = false;
        }

        if (_draggingHorizontalBar)
            _camera.MoveTo(new Vector2((float)(ui.Mouse.Position.X - horizontal.X) / horizontal.Width * map.PixelWidth - horizontal.Width / _camera.Zoom / 2, _camera.TopLeft.Y));
        if (_draggingVerticalBar)
            _camera.MoveTo(new Vector2(_camera.TopLeft.X, (float)(ui.Mouse.Position.Y - vertical.Y) / vertical.Height * map.PixelHeight - vertical.Height / _camera.Zoom / 2));
    }

    private void DrawScrollBars(ICanvas canvas, Rectangle fullArea, TileMap map)
    {
        var (horizontal, vertical) = Bars(fullArea);
        canvas.Fill(new Rectangle(fullArea.X, horizontal.Y, fullArea.Width, BarSize), Theme.Panel);
        canvas.Fill(new Rectangle(vertical.X, fullArea.Y, BarSize, fullArea.Height), Theme.Panel);

        var (x, width) = Thumb(_camera.TopLeft.X, horizontal.Width / _camera.Zoom, map.PixelWidth, horizontal.Width);
        var (y, height) = Thumb(_camera.TopLeft.Y, vertical.Height / _camera.Zoom, map.PixelHeight, vertical.Height);
        canvas.Fill(new Rectangle(horizontal.X + x, horizontal.Y + 2, width, BarSize - 4), Theme.ScrollBar);
        canvas.Fill(new Rectangle(vertical.X + 2, vertical.Y + y, BarSize - 4, height), Theme.ScrollBar);
    }

    private static (int Start, int Length) Thumb(float position, float view, int mapSize, int barLength)
    {
        var start = Math.Clamp(position / mapSize, 0, 1);
        var end = Math.Clamp((position + view) / mapSize, 0, 1);
        return ((int)(start * barLength), Math.Max(8, (int)((end - start) * barLength)));
    }

    private static Rectangle Inner(Rectangle area) => new(area.X, area.Y, area.Width - BarSize, area.Height - BarSize);

    private static (Rectangle Horizontal, Rectangle Vertical) Bars(Rectangle area) =>
        (new Rectangle(area.X, area.Bottom - BarSize, area.Width - BarSize, BarSize), new Rectangle(area.Right - BarSize, area.Y, BarSize, area.Height - BarSize));

    private void UpdateObjects(UiContext ui, bool pressed, Point world)
    {
        if (pressed)
        {
            if (session.ObjectAt(world) is { } clicked)
            {
                session.SelectedObjectId = clicked.Id;
                _dragStart = _cell;
            }
            else
            {
                session.SelectedObjectId = null;
            }

            if (IsDoubleClick())
            {
                _dragStart = null;
                if (session.SelectedObject is null)
                    session.PlaceObject(_cell);
                if (session.SelectedObject is not null)
                    editObject();
            }
        }

        if (!ui.Mouse.LeftReleased || _dragStart is not { } start)
            return;

        _dragStart = null;
        session.MoveSelectedObject(_cell.X - start.X, _cell.Y - start.Y);
    }

    private static (Point First, Point Last) VisibleCells(ICanvas canvas, TileMap map, Point camera) =>
        (new Point(Math.Max(0, Grid.FloorDiv(camera.X, map.TileWidth)), Math.Max(0, Grid.FloorDiv(camera.Y, map.TileHeight))),
            new Point(Math.Min(map.Width - 1, Grid.FloorDiv(camera.X + canvas.Width, map.TileWidth)), Math.Min(map.Height - 1, Grid.FloorDiv(camera.Y + canvas.Height, map.TileHeight))));

    private static Rectangle CellArea(TileMap map, int x, int y, Point camera, int width = 1, int height = 1) =>
        new(x * map.TileWidth - camera.X, y * map.TileHeight - camera.Y, width * map.TileWidth, height * map.TileHeight);

    private static void DrawOverlay(ICanvas canvas, TileMap map, Point camera, string layerName, Color color)
    {
        if (map.Layer(layerName) is not { } layer)
            return;

        var (first, last) = VisibleCells(canvas, map, camera);
        for (var y = first.Y; y <= last.Y; y++)
        {
            for (var x = first.X; x <= last.X; x++)
            {
                if (layer.GidAt(x, y) != 0)
                    canvas.Fill(CellArea(map, x, y, camera), color);
            }
        }
    }

    private static void DrawGrid(ICanvas canvas, TileMap map, Point camera, int line)
    {
        var (first, last) = VisibleCells(canvas, map, camera);
        for (var x = first.X; x <= last.X; x++)
            canvas.Fill(new Rectangle(x * map.TileWidth - camera.X, -camera.Y, line, map.PixelHeight), Theme.GridLine);
        for (var y = first.Y; y <= last.Y; y++)
            canvas.Fill(new Rectangle(-camera.X, y * map.TileHeight - camera.Y, map.PixelWidth, line), Theme.GridLine);
    }

    private void DrawObjects(ICanvas canvas, MapDocument document, Point camera, int line)
    {
        foreach (var mapObject in document.Objects)
        {
            var area = AreaOf(mapObject, camera);
            if (sprites.Find(mapObject.Sprite) is { } sprite)
                canvas.Sprite(sprite.Path, new Rectangle(0, 0, sprite.Width, sprite.Height), area);
            else
                canvas.Fill(area, Theme.ObjectFill);

            var selected = session.Tool == EditorTool.Objects && mapObject.Id == session.SelectedObjectId;
            Outline(canvas, area, line * (selected ? 4 : 2), selected ? Theme.Outline : Theme.ObjectLine);
            var label = mapObject.Name.Length > 0 ? $"{mapObject.Type}: {mapObject.Name}" : mapObject.Type;
            canvas.Text(label, new Vector2(area.X + 4 * line, area.Y + 6 * line), _camera.Zoom < 0.5f ? 1 : 2, Theme.Text);

            if (selected && _dragStart is { } start)
            {
                var offset = new Point((_cell.X - start.X) * document.Map.TileWidth, (_cell.Y - start.Y) * document.Map.TileHeight);
                Outline(canvas, new Rectangle(area.Location + offset, area.Size), line * 2, Theme.Outline);
            }
        }
    }

    private static Rectangle AreaOf(MapObject mapObject, Point camera) =>
        new((int)mapObject.X - camera.X, (int)EditorSession.TopOf(mapObject) - camera.Y, Math.Max(16, (int)mapObject.Width), Math.Max(16, (int)mapObject.Height));

    private static void DrawMissing(ICanvas canvas, MapDocument document, Point camera, int line)
    {
        foreach (var missing in document.MissingTiles)
        {
            var area = CellArea(document.Map, missing.X, missing.Y, camera);
            if (!area.Intersects(new Rectangle(0, 0, canvas.Width, canvas.Height)))
                continue;

            Outline(canvas, area, line * 3, Theme.Error);
            canvas.Text("?", new Vector2(area.X + 24, area.Y + 20), 3, Theme.Error);
        }
    }

    private static void DrawBlame(ICanvas canvas, TileMap map, Point camera, BlameMap blame)
    {
        var (first, last) = VisibleCells(canvas, map, camera);
        for (var y = first.Y; y <= last.Y; y++)
        {
            for (var x = first.X; x <= last.X;)
            {
                var start = x;
                var person = blame.PersonAt(start, y);
                while (x <= last.X && blame.PersonAt(x, y) == person)
                    x++;
                if (person >= 0)
                    canvas.Fill(CellArea(map, start, y, camera, x - start), Theme.Blame(person));
            }
        }
    }

    private static void DrawObjectBlame(ICanvas canvas, MapDocument document, Point camera, BlameMap blame)
    {
        foreach (var mapObject in document.Objects)
        {
            if (blame.PersonOf(mapObject.Id) is >= 0 and var person)
                canvas.Fill(AreaOf(mapObject, camera), Theme.Blame(person));
        }
    }

    private void DrawHistory(ICanvas canvas, MapDocument document, Point camera, int line)
    {
        if (!history.IsOpen)
            return;

        if (history.Preview is { } preview)
        {
            DrawPreview(canvas, document, preview, camera, line);
            return;
        }

        if (history.Area is { } area)
            Outline(canvas, CellArea(document.Map, area.X, area.Y, camera, area.Width, area.Height), line * 3, Theme.PreviewLine);
        if (history.Cell is { } cell)
            Outline(canvas, CellArea(document.Map, cell.X, cell.Y, camera), line * 3, Theme.PreviewLine);
    }

    private static void DrawPreview(ICanvas canvas, MapDocument document, RevertPreview preview, Point camera, int line)
    {
        var map = document.Map;
        var view = new Rectangle(0, 0, canvas.Width, canvas.Height);
        foreach (var (key, value) in preview.Changes)
        {
            if (key.Kind == EditKind.Tile)
            {
                var cell = CellArea(map, key.Id % map.Width, key.Id / map.Width, camera);
                if (!cell.Intersects(view))
                    continue;

                if (value is PlacedTile tile && key.Name is not (MapLayers.Collision or MapLayers.Encounter) && document.Resolve(tile) is var (tileset, gid))
                    DrawTile(canvas, tileset, gid, cell);
                canvas.Fill(cell, Theme.PreviewFill);
                Outline(canvas, cell, line, Theme.PreviewLine);
            }
            else if (key.Kind == EditKind.Object)
            {
                var shown = (value as PlacedObject ?? document.Get(key) as PlacedObject)?.Object;
                if (shown is null)
                    continue;

                var area = AreaOf(shown, camera);
                canvas.Fill(area, Theme.PreviewFill);
                Outline(canvas, area, line * 3, Theme.PreviewLine);
                canvas.Text(value is null ? $"Remove {shown.Type}" : $"{shown.Type} {shown.Name}", new Vector2(area.X + 4 * line, area.Bottom + 4 * line), 2, Theme.PreviewLine);
            }
        }
    }

    private static void DrawSpawn(ICanvas canvas, TileMap map, Point camera, int line)
    {
        var (x, y) = map.Spawn;
        var area = CellArea(map, x, y, camera);
        Outline(canvas, area, line * 3, Theme.Spawn);
        canvas.Text("Start", new Vector2(area.X + 6 * line, area.Y + map.TileHeight - 20 * line), 1, Theme.Spawn);
    }

    private void DrawPeople(ICanvas canvas, TileMap map, Point camera, int line)
    {
        foreach (var person in live.Others)
        {
            if (person.Cursor is not { X: { } x, Y: { } y } cursor)
                continue;

            var color = Theme.Person(person.Color);
            var area = CellArea(map, x, y, camera);
            Outline(canvas, area, line * 3, color);
            var label = $"{person.Name} ({cursor.Layer})";
            var scale = _camera.Zoom < 0.5f ? 1 : 2;
            var position = new Vector2(area.X, area.Bottom + 4 * line);
            canvas.Text(label, position + new Vector2(line), scale, Theme.Background);
            canvas.Text(label, position, scale, color);
        }
    }

    private void DrawCursor(ICanvas canvas, MapDocument document, Point camera, int line)
    {
        if (_selectionStart is { } start)
        {
            var selection = StampFactory.Between(start, _cell);
            var area = CellArea(document.Map, selection.X, selection.Y, camera, selection.Width, selection.Height);
            canvas.Fill(area, Theme.Selection);
            Outline(canvas, area, line * 2, Theme.Outline);
            return;
        }

        if (HoveredCell is null && !document.IsStroking)
            return;

        if (session.Tool == EditorTool.Paint && !session.PaintsMarkers && !document.IsStroking && session.Brush is { } brush)
        {
            foreach (var stampCell in brush.Cells.OrderBy(c => c.Y))
                DrawGhost(canvas, document, stampCell, camera);

            Outline(canvas, CellArea(document.Map, _cell.X, _cell.Y, camera, brush.Width, brush.Height), line * 2, Theme.Outline);
            return;
        }

        Outline(canvas, CellArea(document.Map, _cell.X, _cell.Y, camera), line * 2, Theme.Outline);
    }

    private void DrawGhost(ICanvas canvas, MapDocument document, StampCell stampCell, Point camera)
    {
        if (document.Resolve(stampCell.Tile) is not var (tileset, gid))
            return;

        var cell = CellArea(document.Map, _cell.X + stampCell.X, _cell.Y + stampCell.Y, camera);
        DrawTile(canvas, tileset, gid, cell);
    }

    private static void DrawTile(ICanvas canvas, Tileset tileset, int gid, Rectangle cell)
    {
        var (sourceX, sourceY) = tileset.SourceOf(gid);
        canvas.Sprite(
            tileset.ImagePath,
            new Rectangle(sourceX, sourceY, tileset.TileWidth, tileset.TileHeight),
            new Rectangle(cell.X, cell.Bottom - tileset.TileHeight, tileset.TileWidth, tileset.TileHeight));
    }

    private static void Outline(ICanvas canvas, Rectangle area, int thickness, Color color)
    {
        canvas.Fill(new Rectangle(area.X, area.Y, area.Width, thickness), color);
        canvas.Fill(new Rectangle(area.X, area.Bottom - thickness, area.Width, thickness), color);
        canvas.Fill(new Rectangle(area.X, area.Y, thickness, area.Height), color);
        canvas.Fill(new Rectangle(area.Right - thickness, area.Y, thickness, area.Height), color);
    }
}
