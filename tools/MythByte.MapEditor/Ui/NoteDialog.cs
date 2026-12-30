using Microsoft.Xna.Framework;
using MythByte.MapEditor.Rendering;
using MythByte.Shared.Validation;

namespace MythByte.MapEditor.Ui;

public class NoteDialog(string title, string confirmText, Action<string> confirm, string initial = "") : IDialog
{
    private const string TextField = "note.text";

    private string _text = initial;
    private string _error = string.Empty;
    private bool _opened;

    public bool Update(UiContext ui, Point windowSize)
    {
        if (!_opened)
        {
            ui.Focus(TextField, _text, FieldLimits.MapNoteTextMaxLength);
            _opened = true;
        }

        var content = DialogFrame.Begin(ui, windowSize, title, 900, 420);
        ui.Label("Only the team sees notes. They are never part of the game.", content.X, content.Y, Theme.TextMuted, content.Width);
        _text = ui.TextArea(TextField, _text, new Rectangle(content.X, content.Y + 24, content.Width, content.Height - DialogFrame.ButtonHeight - 72), FieldLimits.MapNoteTextMaxLength);

        var length = $"{_text.Length} / {FieldLimits.MapNoteTextMaxLength}";
        var y = content.Bottom - DialogFrame.ButtonHeight - 32;
        ui.Label(length, content.Right - EditorFont.MeasureWidth(length, UiContext.TextScale), y, Theme.TextMuted);
        ui.Label(_error, content.X, y, Theme.Error, content.Width - 160);

        if (ui.Button("Cancel", DialogFrame.ButtonArea(content, 0, 2)) || DialogFrame.Cancelled(ui))
            return true;

        if (!ui.Button(confirmText, DialogFrame.ButtonArea(content, 1, 2), true) && !DialogFrame.Confirmed(ui))
            return false;

        if (string.IsNullOrWhiteSpace(_text))
        {
            _error = "Write a text first.";
            return false;
        }

        confirm(_text.Trim());
        return true;
    }
}
