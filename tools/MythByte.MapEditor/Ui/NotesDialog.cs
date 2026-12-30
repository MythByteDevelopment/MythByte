using Microsoft.Xna.Framework;
using MythByte.MapEditor.Notes;
using MythByte.MapEditor.Rendering;
using MythByte.Shared.World.Notes;

namespace MythByte.MapEditor.Ui;

public class NotesDialog(IReadOnlyList<MapNoteResponse> notes, Guid? accountId, Action<MapNoteResponse> choose) : IDialog
{
    private const int Width = 1200;
    private const int Height = 640;
    private const int FilterHeight = 30;
    private const int PlaceWidth = 280;
    private const int DetailsWidth = 300;

    private ScrollState _scroll = new();
    private bool _mine;
    private bool _resolved;

    public bool Update(UiContext ui, Point windowSize)
    {
        var content = DialogFrame.Begin(ui, windowSize, "Notes of all maps", Width, Height);
        if (Filter(ui, content, 0, "Open", !_resolved))
            Show(_mine, false);
        if (Filter(ui, content, 1, "Resolved", _resolved))
            Show(_mine, true);
        if (Filter(ui, content, 2, "My notes", _mine))
            Show(!_mine, _resolved);

        var shown = notes.Where(n => n.ResolvedAt.HasValue == _resolved && (!_mine || n.AssigneeId == accountId || n.AuthorId == accountId)).ToList();
        var top = content.Y + FilterHeight + 12;
        var list = new Rectangle(content.X, top, content.Width, content.Bottom - DialogFrame.ButtonHeight - 16 - top);
        ui.Panel(list);
        if (shown.Count == 0)
            ui.Label("There are no notes here.", list.X + 8, list.Y + 10, maxWidth: list.Width - 16);

        foreach (var (index, area) in _scroll.Rows(ui, list, shown.Count, UiContext.RowHeight))
        {
            var note = shown[index];
            var clicked = ui.Row(string.Empty, area, false);
            var textX = area.X + PlaceWidth;
            var detailsX = area.Right - DetailsWidth;
            ui.Label($"{note.MapName} ({note.X}, {note.Y})", area.X + 8, area.Y + 6, Theme.TextMuted, PlaceWidth - 20);
            ui.Label(note.Text, textX, area.Y + 6, maxWidth: detailsX - textX - 12);
            ui.Label(Details(note), detailsX, area.Y + 6, Theme.TextMuted, DetailsWidth - 8);
            if (!clicked)
                continue;

            choose(note);
            return true;
        }

        return ui.Button("Close", DialogFrame.ButtonArea(content, 0, 1)) || DialogFrame.Cancelled(ui);
    }

    private static bool Filter(UiContext ui, Rectangle content, int index, string text, bool active) =>
        ui.Button(text, new Rectangle(content.X + index * 148, content.Y, 140, FilterHeight), active);

    private static string Details(MapNoteResponse note)
    {
        var summary = NoteText.Summary(note);
        return summary.Length == 0 ? $"by {note.Author}" : $"by {note.Author}, {summary}";
    }

    private void Show(bool mine, bool resolved)
    {
        _mine = mine;
        _resolved = resolved;
        _scroll = new ScrollState();
    }
}
