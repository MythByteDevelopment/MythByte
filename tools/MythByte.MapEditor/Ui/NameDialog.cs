using Microsoft.Xna.Framework;
using MythByte.MapEditor.Rendering;

namespace MythByte.MapEditor.Ui;

public class NameDialog(string title, string label, Action<string> confirm, string initial = "", string confirmText = "Save") : IDialog
{
    private const string NameField = "name.value";

    private string _name = initial;
    private string _error = string.Empty;
    private bool _opened;

    public bool Update(UiContext ui, Point windowSize)
    {
        if (!_opened)
        {
            ui.Focus(NameField, _name);
            _opened = true;
        }

        var content = DialogFrame.Begin(ui, windowSize, title, 900, 250);
        ui.Label(label, content.X, content.Y, maxWidth: content.Width);
        _name = ui.TextInput(NameField, _name, new Rectangle(content.X, content.Y + 22, content.Width, 34)) ?? _name;
        ui.Label(_error, content.X, content.Y + 70, Theme.Error, content.Width);

        if (ui.Button("Cancel", DialogFrame.ButtonArea(content, 0, 2)) || DialogFrame.Cancelled(ui))
            return true;

        if (!ui.Button(confirmText, DialogFrame.ButtonArea(content, 1, 2), true) && !DialogFrame.Confirmed(ui))
            return false;

        try
        {
            confirm(_name.Trim());
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _error = exception.Message;
            return false;
        }
    }
}
