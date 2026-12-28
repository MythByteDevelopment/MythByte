using Microsoft.Xna.Framework.Graphics;

namespace MythByte.Client.Rendering;

public interface IScreenshots
{
    void Initialize(GraphicsDevice graphicsDevice);
    byte[]? Take(Action<ICanvas> draw);
}
