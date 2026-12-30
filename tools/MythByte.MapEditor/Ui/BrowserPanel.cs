using Microsoft.Xna.Framework;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Server;
using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Ui;

public class BrowserPanel(EditorSession session, EditorCommands commands, MapStorage storage, TilesetLibrary tilesets, StampLibrary stamps, PalettePanel palette)
{
    private const int TabHeight = 28;

    private readonly HashSet<string> _collapsedMaps = [];
    private readonly HashSet<string> _collapsedTilesets = [];
    private readonly ScrollState _mapScroll = new();
    private readonly ScrollState _tilesetScroll = new();
    private readonly ScrollState _stampScroll = new();
    private BrowserTab _tab = BrowserTab.Maps;
    private IReadOnlyList<string> _maps = storage.Names;
    private HashSet<string> _unsent = [];
    private IReadOnlyList<Stamp> _stamps = [];
    private string? _stampsFor;

    public void Reload()
    {
        _maps = storage.Names;
        _unsent = _maps.Where(storage.HasDraft).ToHashSet(StringComparer.Ordinal);
        _stampsFor = null;
    }

    public void Update(UiContext ui, Rectangle area)
    {
        ui.Panel(area);
        var tabs = Enum.GetValues<BrowserTab>();
        var width = area.Width / tabs.Length;
        for (var i = 0; i < tabs.Length; i++)
        {
            if (ui.Button(tabs[i].ToString(), new Rectangle(area.X + i * width + 1, area.Y + 1, width - 2, TabHeight - 2), _tab == tabs[i]))
                _tab = tabs[i];
        }

        var list = new Rectangle(area.X + 1, area.Y + TabHeight + 2, area.Width - 2, area.Height - TabHeight - 4);
        switch (_tab)
        {
            case BrowserTab.Maps:
                DrawMaps(ui, list);
                break;
            case BrowserTab.Tilesets:
                DrawTilesets(ui, list);
                break;
            case BrowserTab.Stamps:
                DrawStamps(ui, list);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(ui), _tab, null);
        }
    }

    private void DrawMaps(UiContext ui, Rectangle area)
    {
        var current = session.MapName;
        var names = current.Length == 0 || _maps.Contains(current) ? _maps : [.. _maps, current];
        var rows = MapTree.Rows(names, _collapsedMaps);

        if (rows.Count == 0)
            ui.Label("No maps yet. Choose File, New.", area.X + 10, area.Y + 10, maxWidth: area.Width - 20);

        foreach (var (index, rowArea) in _mapScroll.Rows(ui, area, rows.Count, UiContext.RowHeight))
        {
            var row = rows[index];
            var isCurrent = !row.IsFolder && row.Path == current;
            var label = row.IsFolder
                ? (_collapsedMaps.Contains(row.Path) ? "+ " : "- ") + row.Label
                : row.Label + (_unsent.Contains(row.Path) ? " (changes not sent)" : string.Empty);

            if (!ui.Row(label, rowArea, isCurrent, row.Depth * 20))
                continue;

            if (row.IsFolder)
                Toggle(_collapsedMaps, row.Path);
            else if (!isCurrent)
                commands.OpenMap(row.Path);
        }
    }

    private void DrawTilesets(UiContext ui, Rectangle area)
    {
        var rows = TilesetTree.Rows(tilesets.Tilesets, _collapsedTilesets);
        foreach (var (index, rowArea) in _tilesetScroll.Rows(ui, area, rows.Count, UiContext.RowHeight))
        {
            var row = rows[index];
            var label = row.IsFolder ? (_collapsedTilesets.Contains(row.Path) ? "+ " : "- ") + row.Label : row.Label;
            if (!ui.Row(label, rowArea, !row.IsFolder && row.Tileset!.SourcePath == palette.Selected?.SourcePath, row.Depth * 20))
                continue;

            if (row.IsFolder)
                Toggle(_collapsedTilesets, row.Path);
            else
                palette.Select(row.Tileset!);
        }
    }

    private void DrawStamps(UiContext ui, Rectangle area)
    {
        if (palette.Selected is not { } tileset)
            return;

        if (_stampsFor != tileset.SourcePath)
        {
            _stampsFor = tileset.SourcePath;
            _stamps = [];
            session.Try(() => _stamps = stamps.For(tileset));
        }

        ui.Label($"Stamps of {tileset.Name}", area.X + 10, area.Y + 12, maxWidth: area.Width - 180);
        if (ui.Button("Save stamp", new Rectangle(area.Right - 154, area.Y + 4, 148, 28), enabled: session.Brush is not null))
            commands.SaveStamp();

        var list = new Rectangle(area.X, area.Y + 36, area.Width, area.Height - 36);
        foreach (var (index, rowArea) in _stampScroll.Rows(ui, list, _stamps.Count, UiContext.RowHeight))
            DrawStamp(ui, rowArea, tileset, _stamps[index]);
    }

    private void DrawStamp(UiContext ui, Rectangle area, Tileset tileset, Stamp stamp)
    {
        if (ui.Button("X", new Rectangle(area.Right - 30, area.Y + 1, 28, area.Height - 2)))
        {
            session.Try(() => stamps.Delete(tileset, stamp.Name));
            _stampsFor = null;
            return;
        }

        if (!ui.Row($"{stamp.Name} ({stamp.Width} x {stamp.Height})", new Rectangle(area.X, area.Y, area.Width - 34, area.Height), ReferenceEquals(session.Brush, stamp)))
            return;

        if (session.PaintsMarkers)
            session.SelectLayer(MapLayers.Ground);
        session.Brush = stamp;
        session.Tool = EditorTool.Paint;
    }

    private static void Toggle(HashSet<string> collapsed, string path)
    {
        if (!collapsed.Remove(path))
            collapsed.Add(path);
    }
}
