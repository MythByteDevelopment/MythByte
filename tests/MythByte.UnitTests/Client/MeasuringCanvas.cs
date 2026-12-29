using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Xna.Framework;
using MythByte.Client.Rendering;
using MythByte.Client.Rendering.Fonts;

namespace MythByte.UnitTests.Client;

public class MeasuringCanvas : ICanvas
{
    private const int Descender = 7;

    private static readonly GameFonts Fonts = new(GameFonts.DefaultDirectory, NullLogger<GameFonts>.Instance);

    private readonly List<Rectangle> _panels = [];

    public int Width => VirtualScreen.Width;
    public int Height => VirtualScreen.Height;
    public List<(string Text, Rectangle Area, Rectangle Panel)> Texts { get; } = [];

    public void Fill(Rectangle area, Color color)
    {
        if (area.Width == Width && area.Height == Height)
        {
            _panels.Clear();
            Texts.Clear();
        }

        _panels.Add(area);
    }

    public void Sprite(string texturePath, Rectangle source, Rectangle destination) { }

    public int MeasureText(string text, int scale) => Fonts.Measure(text) * scale;

    public int TextHeight(int scale) => Fonts.TextHeight * scale;

    public void Text(string text, Vector2 position, int scale, Color color) =>
        Add(text, new Rectangle((int)position.X, (int)position.Y, MeasureText(text, scale), TextHeight(scale) + Descender * scale));

    public void TextCentered(string text, int y, int scale, Color color) =>
        Text(text, new Vector2((Width - MeasureText(text, scale)) / 2, y), scale, color);

    public void TitleCentered(string text, int y, int scale, Color color)
    {
        var width = Fonts.Measure(text, title: true) * scale;
        Add(text, new Rectangle((Width - width) / 2, y, width, TextHeight(scale) + Descender * scale));
    }

    private void Add(string text, Rectangle area)
    {
        if (area.Width > 0)
            Texts.Add((text, area, _panels.FirstOrDefault(panel => panel.Intersects(area) && !panel.Contains(area), new Rectangle(0, 0, Width, Height))));
    }
}
