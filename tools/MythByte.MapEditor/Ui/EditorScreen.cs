using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.Client.Rendering;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Input;
using MythByte.MapEditor.Live;
using MythByte.MapEditor.Notes;
using MythByte.MapEditor.Rendering;
using MythByte.MapEditor.Server;
using MythByte.MapEditor.Updates;
using MythByte.Shared.Maps;
using MythByte.Shared.World.Live;

namespace MythByte.MapEditor.Ui;

public class EditorScreen
{
    private const int PanelWidth = 544;
    private const int StatusHeight = 30;
    private const int Top = MenuBar.Height + Toolbar.Height;
    private const float PaletteShare = 0.62f;

    private static readonly Dictionary<Keys, EditorTool> ToolKeys = new()
    {
        [Keys.B] = EditorTool.Paint,
        [Keys.E] = EditorTool.Erase,
        [Keys.I] = EditorTool.Pick,
        [Keys.F] = EditorTool.Fill,
        [Keys.R] = EditorTool.Rectangle,
        [Keys.O] = EditorTool.Objects,
        [Keys.P] = EditorTool.Spawn
    };

    private readonly EditorSession _session;
    private readonly MapStorage _storage;
    private readonly LiveSession _live;
    private readonly ServerWork _work;
    private readonly UiContext _ui;
    private readonly EditorCommands _commands;
    private readonly LoginView _login;
    private readonly MenuBar _menu;
    private readonly Toolbar _toolbar;
    private readonly BrowserPanel _browser;
    private readonly PalettePanel _palette;
    private readonly ObjectPanel _objects;
    private readonly NotesPanel _notesPanel;
    private readonly NoteBoard _notes;
    private readonly MapView _map;
    private readonly DrawList _panels = new();
    private readonly DrawList _world = new();
    private readonly List<IDialog> _dialogs = [];
    private bool _loginShown;

    public EditorScreen(EditorSession session, MapStorage storage, LiveSession live, NoteBoard notes, ServerWork work, TilesetLibrary tilesets, SpriteLibrary sprites, StampLibrary stamps, EditorUpdater updater, MouseInput mouse, IInputService keyboard)
    {
        _session = session;
        _storage = storage;
        _live = live;
        _notes = notes;
        _work = work;
        _ui = new UiContext(mouse, keyboard) { Canvas = _panels };
        _commands = new EditorCommands(session, storage, notes, Open, ReloadBrowser, OnRefreshed);
        _login = new LoginView(storage, work, updater, () => ExitConfirmed?.Invoke());
        _map = new MapView(session, live, sprites, notes, _commands);
        _menu = new MenuBar(session, storage, live, _commands, _map, notes, RequestExit);
        _toolbar = new Toolbar(session, _commands, _map, notes);
        _palette = new PalettePanel(session, tilesets);
        _notesPanel = new NotesPanel(session, notes, _commands);
        _objects = new ObjectPanel(session, sprites);
        _browser = new BrowserPanel(session, _commands, storage, tilesets, stamps, _palette);

        storage.MapsChanged += ReloadBrowser;
        storage.LoginNeeded += _login.Show;
        storage.DraftFound += _commands.ShowDraft;
        notes.FocusRequested += _map.CenterOn;
        storage.OlderTilesetsFound += _commands.ShowOlderTilesets;
    }

    public event Action? ExitConfirmed;
    public event Action? Refreshed;

    public bool HasDialog => _dialogs.Count > 0;
    public IEnumerable<string> Texts => _panels.Texts;

    public void LoadContent()
    {
        _session.LoadContent();
        _browser.Reload();
    }

    public void RequestExit()
    {
        if (_work.IsBusy)
            return;

        if (!_storage.CanEdit)
            ExitConfirmed?.Invoke();
        else if (!HasDialog)
            _commands.WhenSent(() => ExitConfirmed?.Invoke());
    }

    public void Update(float elapsedSeconds, Point size)
    {
        _storage.Update(elapsedSeconds);
        _work.Update();
        if (_loginShown && _storage.CanEdit)
            _ui.Blur();
        _loginShown = !_storage.CanEdit;
        var busy = _work.IsBusy;
        var dialog = _dialogs.LastOrDefault();
        var viewport = Viewport(size);
        _panels.Reset(size.X, size.Y);
        _world.Reset(size.X, size.Y);

        if (!_storage.CanEdit)
        {
            _menu.Close();
            _ui.Enabled = !busy;
            _ui.BeginFrame();
            _login.Update(_ui, size);
            _ui.EndFrame();
            return;
        }

        var menuWasOpen = _menu.IsOpen;
        _ui.Enabled = dialog is null && !menuWasOpen && !busy;
        _ui.BeginFrame();

        if (_ui.Enabled && !_ui.HasFocus)
            UpdateShortcuts();

        _toolbar.Update(_ui, MenuBar.Height, size.X);
        var paletteArea = PaletteArea(size);
        if (_session is { Tool: EditorTool.Objects, Document: not null })
            _objects.Update(_ui, paletteArea);
        else if (_session is { Tool: EditorTool.Notes, Document: not null })
            _notesPanel.Update(_ui, paletteArea);
        else
            _palette.Update(_ui, paletteArea);
        _browser.Update(_ui, new Rectangle(0, paletteArea.Bottom, PanelWidth, size.Y - StatusHeight - paletteArea.Bottom));

        if (!HasDialog || dialog is not null)
            _map.Update(_ui, viewport, elapsedSeconds);

        ShowCursor();
        if (_session is { ShowPeople: true, Document: not null })
            PeoplePanel.Draw(_ui, viewport, _live);
        DrawStatus(size);
        _ui.Enabled = dialog is null && !HasDialog && !busy;
        _menu.Update(_ui, size.X);

        if (busy)
        {
            DialogFrame.Begin(_ui, size, _work.Label, 720, 110);
        }
        else if (dialog is not null)
        {
            _ui.Enabled = true;
            if (dialog.Update(_ui, size))
                _dialogs.Remove(dialog);
        }

        _ui.EndFrame();
        _map.Draw(_world, viewport);
    }

    public void Draw(IEditorCanvas canvas)
    {
        _world.Replay(canvas);
        _panels.Replay(canvas);
    }

    public static Rectangle Viewport(Point size) => new(PanelWidth, Top, size.X - PanelWidth, size.Y - Top - StatusHeight);

    public static Rectangle PaletteArea(Point size) => new(0, Top, PanelWidth, (int)((size.Y - Top - StatusHeight) * PaletteShare));

    public Point ScreenOf(Point cell, Point size) => _map.ScreenOf(cell, Viewport(size));

    private void Open(IDialog dialog)
    {
        _session.EndStroke();
        _ui.Blur();
        _menu.Close();
        _dialogs.Add(dialog);
    }

    private void ReloadBrowser() => _browser.Reload();

    private void OnRefreshed()
    {
        _browser.Reload();
        Refreshed?.Invoke();
    }

    private void UpdateShortcuts()
    {
        var keyboard = _ui.Keyboard;
        if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl))
        {
            var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
            if (keyboard.IsKeyPressed(Keys.N))
                _commands.New();
            else if (keyboard.IsKeyPressed(Keys.O))
                _commands.Open();
            else if (keyboard.IsKeyPressed(Keys.Y) || (shift && keyboard.IsKeyPressed(Keys.Z)))
                _session.Redo();
            else if (keyboard.IsKeyPressed(Keys.Z))
                _session.Undo();
            return;
        }

        if (keyboard.IsKeyPressed(Keys.F5))
            _commands.Refresh();
        if (keyboard.IsKeyPressed(Keys.G))
            _session.ShowGrid = !_session.ShowGrid;
        if (keyboard.IsKeyPressed(Keys.C))
            _session.ShowCollision = !_session.ShowCollision;
        if (keyboard.IsKeyPressed(Keys.V))
            _session.ShowEncounter = !_session.ShowEncounter;

        if (_session.Document is null)
            return;

        foreach (var (key, tool) in ToolKeys)
        {
            if (keyboard.IsKeyPressed(key))
                _session.Tool = tool;
        }

        if (keyboard.IsKeyPressed(Keys.N))
            _notes.Open();
        if (keyboard.IsKeyPressed(Keys.M))
            _session.SelectLayer(_session.ActiveLayer);

        for (var i = 0; i < EditorSession.PaintLayers.Count; i++)
        {
            if (keyboard.IsKeyPressed(Keys.D1 + i))
                _session.SelectLayer(EditorSession.PaintLayers[i]);
        }

        if (_session.Tool == EditorTool.Objects && keyboard.IsKeyPressed(Keys.Delete))
            _session.DeleteSelectedObject();
        if (_session is { Tool: EditorTool.Objects, SelectedObject: not null } && keyboard.IsKeyPressed(Keys.Enter))
            _commands.EditObject();
        if (_session.Tool == EditorTool.Notes && keyboard.IsKeyPressed(Keys.Delete))
            _commands.DeleteNote();
        if (_session.Tool == EditorTool.Notes && keyboard.IsKeyPressed(Keys.Enter))
            _commands.EditNote();
        if (keyboard.IsKeyPressed(Keys.Escape))
        {
            _session.SelectedObjectId = null;
            _notes.SelectedId = null;
        }
    }

    private void ShowCursor()
    {
        var layer = _session.Tool switch
        {
            EditorTool.Objects => "Objects",
            EditorTool.Spawn => "Start position",
            EditorTool.Notes => "Notes",
            _ => _session.ActiveLayer
        };
        _live.ShowCursor(new LiveCursor(layer, _map.HoveredCell?.X, _map.HoveredCell?.Y));
    }

    private void DrawStatus(Point size)
    {
        var area = new Rectangle(0, size.Y - StatusHeight, size.X, StatusHeight);
        _ui.Panel(area);

        var hovered = HoverText();
        var hoverWidth = EditorFont.MeasureWidth(hovered, UiContext.TextScale);
        if (_ui.Tooltip is { } tooltip)
            _ui.Label(tooltip, 10, area.Y + 8, Theme.Text, size.X - hoverWidth - 40);
        else
            _ui.Label(_session.Status, 10, area.Y + 8, _session.StatusIsError ? Theme.Error : Theme.Text, size.X - hoverWidth - 40);
        _ui.Label(hovered, size.X - hoverWidth - 10, area.Y + 8, Theme.Text);
    }

    private string HoverText()
    {
        if (_session.Document is not { } document)
            return string.Empty;

        var info = $"{_session.MapName} ({document.Map.Width} x {document.Map.Height})  {_map.Zoom * 100:0}%";
        if (_map.HoveredCell is not { } cell)
            return info;

        var names = new[] { MapLayers.Ground, MapLayers.Decoration }
            .Select(l => document.TileAt(l, cell.X, cell.Y))
            .Where(t => t is not null)
            .Select(t => _session.NameOf(t!));
        return $"{string.Join(" + ", names)}  {info}  {cell.X},{cell.Y}";
    }
}
