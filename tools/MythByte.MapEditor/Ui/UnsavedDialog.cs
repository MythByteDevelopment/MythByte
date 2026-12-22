using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Ui;

public class UnsavedDialog(string mapName, Func<bool> save, Action proceed) : IDialog
{
    public bool Update(UiContext ui, Point windowSize)
    {
        var content = DialogFrame.Begin(ui, windowSize, "Unsaved changes", 640, 220);
        ui.Label($"Save the changes to '{mapName}' first?", content.X, content.Y, maxWidth: content.Width);

        if (ui.Button("Save", DialogFrame.ButtonArea(content, 0, 3), true))
        {
            if (save())
                proceed();

            return true;
        }

        if (ui.Button("Discard", DialogFrame.ButtonArea(content, 1, 3)))
        {
            proceed();
            return true;
        }

        return ui.Button("Cancel", DialogFrame.ButtonArea(content, 2, 3)) || DialogFrame.Cancelled(ui);
    }
}
