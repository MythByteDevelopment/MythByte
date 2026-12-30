using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MythByte.Client.Rendering;

public sealed class ShapeCanvas : IDisposable
{
    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly ITextureCache _textures;

    public ShapeCanvas(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, ITextureCache textures)
    {
        _spriteBatch = spriteBatch;
        _textures = textures;
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
    }

    public void Fill(Rectangle area, Color color) => _spriteBatch.Draw(_pixel, area, color);

    public void Sprite(string texturePath, Rectangle source, Rectangle destination) => Sprite(texturePath, source, destination, Color.White);

    public void Sprite(string texturePath, Rectangle source, Rectangle destination, Color color) =>
        _spriteBatch.Draw(_textures.Get(texturePath), destination, source, color);

    public void Dispose() => _pixel.Dispose();
}
