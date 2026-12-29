using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MythByte.Client.Rendering;

namespace MythByte.MapEditor.Rendering;

public sealed class EditorCanvas(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, ITextureCache textures) : IEditorCanvas, IDisposable
{
    private readonly ShapeCanvas _shapes = new(spriteBatch, graphicsDevice, textures);

    public int Width => graphicsDevice.Viewport.Width;
    public int Height => graphicsDevice.Viewport.Height;

    public void Fill(Rectangle area, Color color) => _shapes.Fill(area, color);

    public void Sprite(string texturePath, Rectangle source, Rectangle destination) => _shapes.Sprite(texturePath, source, destination);

    public void Text(string text, Vector2 position, int scale, Color color) => EditorFont.Draw(spriteBatch, text, position, scale, color);

    public void TextCentered(string text, int y, int scale, Color color) =>
        Text(text, new Vector2((Width - EditorFont.MeasureWidth(text, scale)) / 2, y), scale, color);

    public void TitleCentered(string text, int y, int scale, Color color) => TextCentered(text, y, scale, color);

    public int MeasureText(string text, int scale) => EditorFont.MeasureWidth(text, scale);

    public int TextHeight(int scale) => EditorFont.MeasureHeight(scale);

    public void Icon(string icon, Rectangle area, Color color) => EditorFont.DrawIcon(spriteBatch, icon, area, color);

    public void Dispose() => _shapes.Dispose();
}
