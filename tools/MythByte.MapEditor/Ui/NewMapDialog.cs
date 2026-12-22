using Microsoft.Xna.Framework;
using MythByte.MapEditor.Rendering;

namespace MythByte.MapEditor.Ui;

public class NewMapDialog(Action<string, int, int> create) : IDialog
{
    private const string NameField = "new.name";
    private const string WidthField = "new.width";
    private const string HeightField = "new.height";

    private string _name = string.Empty;
    private string _width = "48";
    private string _height = "32";
    private string _error = string.Empty;
    private bool _opened;

    public bool Update(UiContext ui, Point windowSize)
    {
        if (!_opened)
        {
            ui.Focus(NameField, _name);
            _opened = true;
        }

        var content = DialogFrame.Begin(ui, windowSize, "New map", 640, 340);
        var half = (content.Width - 16) / 2;

        ui.Label("File name (for example town or caves/mine)", content.X, content.Y);
        _name = ui.TextInput(NameField, _name, new Rectangle(content.X, content.Y + 22, content.Width, 34), WidthField) ?? _name;
        ui.Label("Width in tiles", content.X, content.Y + 72);
        _width = ui.TextInput(WidthField, _width, new Rectangle(content.X, content.Y + 94, half, 34), HeightField) ?? _width;
        ui.Label("Height in tiles", content.X + half + 16, content.Y + 72);
        _height = ui.TextInput(HeightField, _height, new Rectangle(content.X + half + 16, content.Y + 94, half, 34), NameField) ?? _height;
        ui.Label(_error, content.X, content.Y + 146, EditorColors.Error, content.Width);

        if (ui.Button("Cancel", DialogFrame.ButtonArea(content, 0, 2)) || DialogFrame.Cancelled(ui))
            return true;

        if (!ui.Button("Create", DialogFrame.ButtonArea(content, 1, 2), true) && !DialogFrame.Confirmed(ui))
            return false;

        try
        {
            if (!int.TryParse(_width, out var width) || !int.TryParse(_height, out var height))
                throw new ArgumentException("Width and height must be whole numbers.");

            create(_name.Trim(), width, height);
            return true;
        }
        catch (ArgumentException exception)
        {
            _error = exception.Message;
            return false;
        }
    }
}
