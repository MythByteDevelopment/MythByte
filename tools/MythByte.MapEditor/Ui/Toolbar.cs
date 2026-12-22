using Microsoft.Xna.Framework;
using MythByte.Client.Rendering;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Rendering;

namespace MythByte.MapEditor.Ui;

public class Toolbar(EditorSession session, EditorCommands commands, MapView map)
{
    public const int Height = 40;

    private const int ButtonSize = 34;
    private const int GroupGap = 14;

    private int _x;
    private int _y;

    public void Update(UiContext ui, int y, int width)
    {
        ui.Panel(new Rectangle(0, y, width, Height));
        _x = 6;
        _y = y + 3;
        var document = session.Document;
        var hasMap = document is not null;
        var mapMode = session.Tool is not (EditorTool.Objects or EditorTool.Spawn);

        if (Icon(ui, Icons.New, "New map (Ctrl+N)"))
            commands.New();
        if (Icon(ui, Icons.Open, "Open map (Ctrl+O)"))
            commands.Open();
        if (Icon(ui, Icons.Save, "Save map (Ctrl+S)", enabled: hasMap))
            commands.Save();
        Separator(ui);

        if (Icon(ui, Icons.Undo, "Undo (Ctrl+Z)", enabled: document?.History.CanUndo ?? false))
            document!.Undo();
        if (Icon(ui, Icons.Redo, "Redo (Ctrl+Y)", enabled: document?.History.CanRedo ?? false))
            document!.Redo();
        Separator(ui);

        if (Icon(ui, Icons.Map, "Map mode (M)", mapMode, hasMap))
            session.SelectLayer(session.ActiveLayer);
        if (Icon(ui, Icons.Object, "Object mode (O)", session.Tool == EditorTool.Objects, hasMap))
            session.Tool = EditorTool.Objects;
        if (Icon(ui, Icons.Start, "Start position (P)", session.Tool == EditorTool.Spawn, hasMap))
            session.Tool = EditorTool.Spawn;
        Separator(ui);

        Tool(ui, Icons.Pencil, "Pencil (B)", EditorTool.Paint, hasMap);
        Tool(ui, Icons.Rectangle, "Rectangle (R)", EditorTool.Rectangle, hasMap);
        Tool(ui, Icons.Fill, "Flood fill (F)", EditorTool.Fill, hasMap);
        Tool(ui, Icons.Eraser, "Eraser (E)", EditorTool.Erase, hasMap);
        Tool(ui, Icons.Pick, "Pick tiles (I, or right mouse)", EditorTool.Pick, hasMap);
        Separator(ui);

        foreach (var layer in EditorSession.PaintLayers)
        {
            var area = new Rectangle(_x, _y, PixelFont.MeasureWidth(layer, UiContext.TextScale) + 20, ButtonSize);
            _x += area.Width + 2;
            if (ui.Button(layer, area, session.ActiveLayer == layer && mapMode, hasMap))
                session.SelectLayer(layer);
        }

        Separator(ui);
        if (Icon(ui, Icons.Grid, "Grid (G)", session.ShowGrid))
            session.ShowGrid = !session.ShowGrid;
        if (Icon(ui, Icons.ZoomIn, "Zoom in (Ctrl+Wheel)", enabled: hasMap))
            map.ZoomBy(1);
        if (Icon(ui, Icons.ZoomOut, "Zoom out (Ctrl+Wheel)", enabled: hasMap))
            map.ZoomBy(-1);
        if (Icon(ui, Icons.ActualSize, "Actual size", enabled: hasMap))
            map.ShowActualSize();

        if (document?.MissingTiles.Count > 0 && ui.Button($"Missing tiles: {document.MissingTiles.Count}", new Rectangle(_x + GroupGap, _y, 250, ButtonSize)))
            commands.ShowMissing();
    }

    private void Tool(UiContext ui, string[] icon, string tooltip, EditorTool tool, bool enabled)
    {
        if (Icon(ui, icon, tooltip, session.Tool == tool, enabled))
            session.Tool = tool;
    }

    private bool Icon(UiContext ui, string[] icon, string tooltip, bool active = false, bool enabled = true)
    {
        var area = new Rectangle(_x, _y, ButtonSize, ButtonSize);
        _x += ButtonSize + 2;
        return ui.IconButton(icon, tooltip, area, active, enabled);
    }

    private void Separator(UiContext ui)
    {
        ui.Canvas.Fill(new Rectangle(_x + GroupGap / 2 - 1, _y + 4, 1, ButtonSize - 8), Palette.Stone);
        _x += GroupGap;
    }
}
