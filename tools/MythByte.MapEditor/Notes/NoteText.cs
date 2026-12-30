using MythByte.Client.Rendering;
using MythByte.MapEditor.Rendering;
using MythByte.MapEditor.Ui;
using MythByte.Shared.World.Notes;

namespace MythByte.MapEditor.Notes;

public static class NoteText
{
    public static string When(DateTime moment) => moment.ToLocalTime().ToString("d MMM yyyy HH:mm");

    public static string Summary(MapNoteResponse note)
    {
        var details = new List<string>();
        if (note.Assignee is not null)
            details.Add($"for {note.Assignee}");
        if (note.Replies.Count > 0)
            details.Add(note.Replies.Count == 1 ? "1 reply" : $"{note.Replies.Count} replies");
        if (note.ResolvedAt is not null)
            details.Add("resolved");

        return string.Join(", ", details);
    }

    public static IReadOnlyList<string> Wrap(string text, int width) =>
        TextWrap.TypedLines(text, width, part => EditorFont.MeasureWidth(part, UiContext.TextScale));
}
