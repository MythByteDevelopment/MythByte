using Microsoft.Xna.Framework;
using MythByte.Client.Rendering;

namespace MythByte.MapEditor.Rendering;

public interface IEditorCanvas : ICanvas
{
    void Icon(string icon, Rectangle area, Color color);
}
