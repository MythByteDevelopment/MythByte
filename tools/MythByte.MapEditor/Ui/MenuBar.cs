using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Live;
using MythByte.MapEditor.Notes;
using MythByte.MapEditor.Rendering;
using MythByte.MapEditor.Server;

namespace MythByte.MapEditor.Ui;

public class MenuBar(EditorSession session, MapStorage storage, LiveSession live, EditorCommands commands, MapView map, NoteBoard notes, Action exit)
{
    public const int Height = 28;

    private const int ItemHeight = 28;
    private const int MenuWidth = 330;

    private int? _open;

    public bool IsOpen => _open is not null;

    public void Close() => _open = null;

    public void Update(UiContext ui, int width)
    {
        ui.Canvas.Fill(new Rectangle(0, 0, width, Height), Theme.Control);
        var menus = Menus();
        var x = 4;
        Rectangle? openArea = null;
        var clickedTitle = false;

        for (var i = 0; i < menus.Count; i++)
        {
            var area = new Rectangle(x, 0, EditorFont.MeasureWidth(menus[i].Title, UiContext.TextScale) + 24, Height);
            x += area.Width;

            if (ui.Button(menus[i].Title, area, _open == i))
            {
                _open = _open == i ? null : i;
                clickedTitle = true;
            }
            else if (_open is not null && _open != i && ui.IsOver(area))
            {
                _open = i;
            }

            if (_open == i)
                openArea = area;
        }

        var account = storage.Account is { } user ? $"{user.Username} ({user.Role})" : string.Empty;
        var accountX = width - EditorFont.MeasureWidth(account, UiContext.TextScale) - 10;
        ui.Label(account, accountX, 7);
        if (session.Document is { } document)
            DrawConnection(ui, document.Edits.PendingCount, accountX - 24);

        if (_open is not { } open || openArea is not { } title)
            return;

        DrawItems(ui, menus[open].Items, title.X, clickedTitle);
    }

    private void DrawConnection(UiContext ui, int waiting, int right)
    {
        var text = live.IsLive ? "Live" : waiting == 0 ? "Connecting" : $"Connecting, {waiting} waiting";
        ui.Label(text, right - EditorFont.MeasureWidth(text, UiContext.TextScale), 7, live.IsLive ? Theme.Live : Theme.Error);
    }

    private void DrawItems(UiContext ui, IReadOnlyList<MenuItem> items, int x, bool clickedTitle)
    {
        var area = new Rectangle(x, Height, MenuWidth, items.Count * ItemHeight + 4);
        ui.Panel(area);

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var row = new Rectangle(area.X + 2, area.Y + 2 + i * ItemHeight, area.Width - 4, ItemHeight);
            if (item.Enabled && ui.IsOver(row))
                ui.Canvas.Fill(row, Theme.ControlHover);

            var color = item.Enabled ? Theme.Text : Theme.TextMuted;
            ui.Label(item.Active ? "*" : string.Empty, row.X + 6, row.Y + 7, color);
            ui.Label(item.Text, row.X + 26, row.Y + 7, color);
            ui.Label(item.Shortcut, row.Right - EditorFont.MeasureWidth(item.Shortcut, UiContext.TextScale) - 8, row.Y + 7, Theme.TextMuted);

            if (!item.Enabled || !ui.Clicked(row))
                continue;

            Close();
            item.Run();
            return;
        }

        if ((ui.Mouse.LeftPressed && !clickedTitle && !ui.IsOver(area)) || ui.Keyboard.IsKeyPressed(Keys.Escape))
            Close();
    }

    private List<(string Title, IReadOnlyList<MenuItem> Items)> Menus()
    {
        var document = session.Document;
        var hasMap = document is not null;
        var layers = EditorSession.PaintLayers.Select((l, i) => new MenuItem(l, (i + 1).ToString(), () => session.SelectLayer(l), hasMap, session.ActiveLayer == l));

        return
        [
            ("File",
            [
                new MenuItem("New map", "Ctrl+N", commands.New),
                new MenuItem("Open map", "Ctrl+O", commands.Open),
                new MenuItem("Save as copy", "", commands.SaveCopy, hasMap),
                new MenuItem("Rename map", "", commands.Rename, hasMap),
                new MenuItem("Delete map", "", commands.Delete, hasMap),
                new MenuItem("Deleted maps", "", commands.ShowDeleted),
                new MenuItem("Reload content", "F5", commands.Refresh),
                new MenuItem("Log out", "", commands.LogOut),
                new MenuItem("Exit", "", exit)
            ]),
            ("Edit",
            [
                new MenuItem("Undo", "Ctrl+Z", session.Undo, document?.Edits.CanUndo ?? false),
                new MenuItem("Redo", "Ctrl+Y", session.Redo, document?.Edits.CanRedo ?? false),
                new MenuItem("Edit object", "Enter", commands.EditObject, session.SelectedObject is not null),
                new MenuItem("Delete object", "Del", session.DeleteSelectedObject, session.SelectedObject is not null),
                new MenuItem("Save stamp", "", commands.SaveStamp, session.Brush is not null),
                new MenuItem("Missing tiles", "", commands.ShowMissing, document?.MissingTiles.Count > 0)
            ]),
            ("Mode",
            [
                new MenuItem("Map", "M", () => session.SelectLayer(session.ActiveLayer), hasMap, session.IsMapMode),
                new MenuItem("Objects", "O", () => session.Tool = EditorTool.Objects, hasMap, session.Tool == EditorTool.Objects),
                new MenuItem("Start position", "P", () => session.Tool = EditorTool.Spawn, hasMap, session.Tool == EditorTool.Spawn),
                new MenuItem("Notes", "N", notes.Open, hasMap, session.Tool == EditorTool.Notes)
            ]),
            ("Layer", layers.ToList()),
            ("Draw",
            [
                Tool("Pencil", "B", EditorTool.Paint),
                Tool("Rectangle", "R", EditorTool.Rectangle),
                Tool("Flood fill", "F", EditorTool.Fill),
                Tool("Eraser", "E", EditorTool.Erase),
                Tool("Pick tiles", "I", EditorTool.Pick)
            ]),
            ("View",
            [
                new MenuItem("Zoom in", "Ctrl+Wheel", () => map.ZoomBy(1), hasMap),
                new MenuItem("Zoom out", "Ctrl+Wheel", () => map.ZoomBy(-1), hasMap),
                new MenuItem("Actual size", "", map.ShowActualSize, hasMap),
                new MenuItem("Grid", "G", () => session.ShowGrid = !session.ShowGrid, true, session.ShowGrid),
                new MenuItem("Collision", "C", () => session.ShowCollision = !session.ShowCollision, true, session.ShowCollision),
                new MenuItem("Encounter", "V", () => session.ShowEncounter = !session.ShowEncounter, true, session.ShowEncounter),
                new MenuItem("People", "", () => session.ShowPeople = !session.ShowPeople, true, session.ShowPeople)
            ]),
            ("Notes",
            [
                new MenuItem("Notes of all maps", "", commands.ShowAllNotes),
                new MenuItem("Show notes", "", () => notes.ShowNotes = !notes.ShowNotes, true, notes.ShowNotes),
                new MenuItem("Show resolved notes", "", () => notes.ShowResolved = !notes.ShowResolved, true, notes.ShowResolved)
            ])
        ];
    }

    private MenuItem Tool(string text, string shortcut, EditorTool tool) =>
        new(text, shortcut, () => session.Tool = tool, session.Document is not null, session.Tool == tool);
}
