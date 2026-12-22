using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Ui;

public interface IDialog
{
    bool Update(UiContext ui, Point windowSize);
}
