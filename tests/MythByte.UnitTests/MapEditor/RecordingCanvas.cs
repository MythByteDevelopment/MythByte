using Microsoft.Xna.Framework;
using MythByte.MapEditor.Rendering;

namespace MythByte.UnitTests.MapEditor;

public sealed class RecordingCanvas(Point size) : IEditorCanvas
{
    public int Width => size.X;
    public int Height => size.Y;
    public List<(string Text, Color Color)> Labels { get; } = [];
    public Dictionary<string, Point> Positions { get; } = [];

    public void Fill(Rectangle area, Color color)
    {
    }

    public void Sprite(string path, Rectangle source, Rectangle destination)
    {
    }

    public void Icon(string icon, Rectangle area, Color color)
    {
    }

    public void TextCentered(string text, int y, int scale, Color color)
    {
    }

    public void TitleCentered(string text, int y, int scale, Color color)
    {
    }

    public int MeasureText(string text, int scale) => EditorFont.MeasureWidth(text, scale);

    public int TextHeight(int scale) => EditorFont.MeasureHeight(scale);

    public void Text(string text, Vector2 position, int scale, Color color)
    {
        Labels.Add((text, color));
        Positions[text] = position.ToPoint();
    }
}
