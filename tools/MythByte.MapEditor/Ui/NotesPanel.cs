using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Notes;
using MythByte.MapEditor.Rendering;
using MythByte.Shared.Validation;
using MythByte.Shared.World.Notes;

namespace MythByte.MapEditor.Ui;

public class NotesPanel(EditorSession session, NoteBoard notes, EditorCommands commands)
{
    private const int ButtonHeight = 30;
    private const int ButtonGap = 8;
    private const int LineHeight = 20;
    private const int ReplyHeight = 74;

    private readonly Dictionary<Guid, string> _replies = [];
    private readonly ScrollState _listScroll = new();
    private ScrollState _textScroll = new();
    private MapNoteResponse? _shown;
    private IReadOnlyList<(string Text, Color Color)> _lines = [];

    public void Update(UiContext ui, Rectangle area)
    {
        ui.Panel(area);
        var content = new Rectangle(area.X + 10, area.Y + 12, area.Width - 20, area.Height - 22);
        if (notes.Selected is { } note)
            DrawNote(ui, content, note);
        else
            DrawList(ui, content);
    }

    private void DrawList(UiContext ui, Rectangle content)
    {
        ui.Label("Double-click a tile or drag over an area to place a note", content.X, content.Y, maxWidth: content.Width);
        var y = content.Y + 24;
        if (ui.Button("Show notes", ButtonArea(content, y, 0, 3), notes.ShowNotes))
            notes.ShowNotes = !notes.ShowNotes;
        if (ui.Button("Show resolved", ButtonArea(content, y, 1, 3), notes.ShowResolved))
            notes.ShowResolved = !notes.ShowResolved;
        if (ui.Button("All maps", ButtonArea(content, y, 2, 3)))
            commands.ShowAllNotes();

        y += ButtonHeight + 14;
        ui.Label("On this map", content.X, y);
        y += 20;
        var list = new Rectangle(content.X, y, content.Width, content.Bottom - y);
        ui.Panel(list);

        var listed = notes.Listed.ToList();
        if (listed.Count == 0)
            ui.Label("There are no notes here.", list.X + 8, list.Y + 8, maxWidth: list.Width - 16);

        foreach (var (index, rowArea) in _listScroll.Rows(ui, list, listed.Count, UiContext.RowHeight))
        {
            var note = listed[index];
            var clicked = ui.Row(string.Empty, rowArea, false);
            var details = NoteText.Summary(note);
            var detailsWidth = Math.Min(EditorFont.MeasureWidth(details, UiContext.TextScale), rowArea.Width / 2);
            ui.Label(note.Text, rowArea.X + 8, rowArea.Y + 6, note.ResolvedAt is null ? Theme.Text : Theme.TextMuted, rowArea.Width - detailsWidth - 28);
            ui.Label(details, rowArea.Right - detailsWidth - 8, rowArea.Y + 6, Theme.TextMuted, detailsWidth);
            if (clicked)
                session.Try(() => notes.Focus(note.Id));
        }
    }

    private void DrawNote(UiContext ui, Rectangle content, MapNoteResponse note)
    {
        Show(note, content.Width - 24);

        var y = content.Y;
        if (ui.Button("Back", ButtonArea(content, y, 0, 4)))
            notes.SelectedId = null;
        if (ui.Button(note.ResolvedAt is null ? "Resolve" : "Open again", ButtonArea(content, y, 1, 4)))
            session.Try(() => notes.Resolve(note.Id, note.ResolvedAt is null));
        if (ui.Button("Edit", ButtonArea(content, y, 2, 4)))
            commands.EditNote();
        if (ui.Button("Delete", ButtonArea(content, y, 3, 4)))
            commands.DeleteNote();

        y += ButtonHeight + 12;
        ui.Label($"By {note.Author}, {NoteText.When(note.CreatedAt)}", content.X, y, maxWidth: content.Width);
        y += 22;
        if (note.ResolvedAt is { } resolvedAt)
        {
            ui.Label($"Resolved by {note.ResolvedBy}, {NoteText.When(resolvedAt)}", content.X, y, Theme.Live, content.Width);
            y += 22;
        }

        ui.Label(note.Assignee is null ? "Not assigned" : $"Assigned to {note.Assignee}", content.X, y + 9, maxWidth: content.Width - 130);
        if (ui.Button("Assign", new Rectangle(content.Right - 120, y, 120, ButtonHeight)))
            commands.AssignNote();
        y += ButtonHeight + 8;

        var replyTop = content.Bottom - ButtonHeight - 8 - ReplyHeight;
        var text = new Rectangle(content.X, y, content.Width, replyTop - 10 - y);
        ui.Panel(text);
        var rows = new Rectangle(text.X, text.Y + 6, text.Width, text.Height - 8);
        foreach (var (index, rowArea) in _textScroll.Rows(ui, rows, _lines.Count, LineHeight))
            ui.Label(_lines[index].Text, rowArea.X + 8, rowArea.Y + 3, _lines[index].Color);

        DrawReply(ui, content, note, replyTop);
    }

    private void DrawReply(UiContext ui, Rectangle content, MapNoteResponse note, int y)
    {
        var field = $"note.{note.Id}.reply";
        var send = ui.EditedValue(field) is not null && ui.Keyboard.IsKeyPressed(Keys.Enter);
        var reply = ui.TextArea(field, _replies.GetValueOrDefault(note.Id, string.Empty), new Rectangle(content.X, y, content.Width, ReplyHeight), FieldLimits.MapNoteTextMaxLength, "Write a reply");
        _replies[note.Id] = reply;

        var canSend = !string.IsNullOrWhiteSpace(reply);
        send |= ui.Button("Reply", new Rectangle(content.Right - 120, content.Bottom - ButtonHeight, 120, ButtonHeight), enabled: canSend);
        if (!send || !canSend)
            return;

        ui.Blur();
        session.Try(() => notes.Reply(note.Id, reply.Trim(), () => _replies.Remove(note.Id)));
    }

    private void Show(MapNoteResponse note, int width)
    {
        if (ReferenceEquals(_shown, note))
            return;

        if (_shown?.Id != note.Id)
            _textScroll = new ScrollState();

        _shown = note;
        var lines = NoteText.Wrap(note.Text, width).Select(l => (l, Theme.Text)).ToList();
        foreach (var reply in note.Replies)
        {
            lines.Add((string.Empty, Theme.Text));
            lines.Add(($"{reply.Author}, {NoteText.When(reply.CreatedAt)}", Theme.TextMuted));
            lines.AddRange(NoteText.Wrap(reply.Text, width).Select(l => (l, Theme.Text)));
        }

        _lines = lines;
    }

    private static Rectangle ButtonArea(Rectangle content, int y, int index, int count)
    {
        var width = (content.Width - (count - 1) * ButtonGap) / count;
        return new Rectangle(content.X + index * (width + ButtonGap), y, width, ButtonHeight);
    }
}
