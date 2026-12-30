using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MythByte.Client.Rendering;

namespace MythByte.MapEditor.Rendering;

public sealed class EditorCanvas(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, ITextureCache textures) : IEditorCanvas, IDisposable
{
    private readonly Canvas _canvas = new(spriteBatch, graphicsDevice, textures);

    public int Width => graphicsDevice.Viewport.Width;
    public int Height => graphicsDevice.Viewport.Height;

    public void Fill(Rectangle area, Color color) => _canvas.Fill(area, color);

    public void Sprite(string texturePath, Rectangle source, Rectangle destination) => _canvas.Sprite(texturePath, source, destination);

    public void Text(string text, Vector2 position, int scale, Color color) => EditorFont.Draw(spriteBatch, text, position, scale, color);

    public void TextCentered(string text, int y, int scale, Color color) =>
        Text(text, new Vector2((Width - EditorFont.MeasureWidth(text, scale)) / 2, y), scale, color);

    public void Icon(string icon, Rectangle area, Color color) => EditorFont.DrawIcon(spriteBatch, icon, area, color);

    public void Dispose() => _canvas.Dispose();
}
