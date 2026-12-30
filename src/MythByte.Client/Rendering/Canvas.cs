using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MythByte.Client.Rendering.Fonts;

namespace MythByte.Client.Rendering;

public sealed class Canvas(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, ITextureCache textures, IGameFonts fonts) : ICanvas, IDisposable
{
    private readonly ShapeCanvas _shapes = new(spriteBatch, graphicsDevice, textures);

    public int Width => VirtualScreen.Width;
    public int Height => VirtualScreen.Height;

    public void Fill(Rectangle area, Color color) => _shapes.Fill(area, color);

    public void Sprite(string texturePath, Rectangle source, Rectangle destination) => _shapes.Sprite(texturePath, source, destination);

    public int MeasureText(string text, int scale) => fonts.Measure(text) * scale;

    public int TextHeight(int scale) => fonts.TextHeight * scale;

    public void Text(string text, Vector2 position, int scale, Color color) => Draw(fonts.Place(text), position.ToPoint(), scale, color);

    public void TextCentered(string text, int y, int scale, Color color) =>
        Draw(fonts.Place(text), new Point((Width - MeasureText(text, scale)) / 2, y), scale, color);

    public void TitleCentered(string text, int y, int scale, Color color) =>
        Draw(fonts.Place(text, title: true), new Point((Width - fonts.Measure(text, title: true) * scale) / 2, y), scale, color);

    public void Dispose() => _shapes.Dispose();

    private void Draw(IReadOnlyList<PlacedGlyph> placed, Point position, int scale, Color color)
    {
        foreach (var (font, glyph, offset, _) in placed)
        {
            var x = position.X + offset * scale;

            if (glyph is null)
            {
                DrawBox(new Rectangle(x, position.Y, font.BoxWidth * scale, font.CapHeight * scale), scale, color);
                continue;
            }

            var destination = new Rectangle(x, position.Y + (font.CapHeight - glyph.Baseline) * scale, glyph.Source.Width * scale, glyph.Source.Height * scale);
            _shapes.Sprite(font.TexturePath, glyph.Source, destination, glyph.Colored ? Color.White : color);
        }
    }

    private void DrawBox(Rectangle area, int line, Color color)
    {
        _shapes.Fill(new Rectangle(area.X, area.Y, area.Width, line), color);
        _shapes.Fill(new Rectangle(area.X, area.Bottom - line, area.Width, line), color);
        _shapes.Fill(new Rectangle(area.X, area.Y + line, line, area.Height - line * 2), color);
        _shapes.Fill(new Rectangle(area.Right - line, area.Y + line, line, area.Height - line * 2), color);
    }
}
