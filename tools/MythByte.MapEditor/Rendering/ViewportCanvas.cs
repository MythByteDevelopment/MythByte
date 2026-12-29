using Microsoft.Xna.Framework;
using MythByte.Client.Rendering;

namespace MythByte.MapEditor.Rendering;

public class ViewportCanvas(ICanvas target, Rectangle area, float zoom = 1f) : ICanvas
{
    public int Width { get; } = (int)MathF.Ceiling(area.Width / zoom);
    public int Height { get; } = (int)MathF.Ceiling(area.Height / zoom);

    public void Fill(Rectangle rectangle, Color color) => target.Fill(Transform(rectangle), color);

    public void Sprite(string texturePath, Rectangle source, Rectangle destination) => target.Sprite(texturePath, source, Transform(destination));

    public void Text(string text, Vector2 position, int scale, Color color) =>
        target.Text(text, new Vector2(area.X + position.X * zoom, area.Y + position.Y * zoom), scale, color);

    public void TextCentered(string text, int y, int scale, Color color) =>
        Text(text, new Vector2((Width - EditorFont.MeasureWidth(text, scale) / zoom) / 2, y), scale, color);

    public void TitleCentered(string text, int y, int scale, Color color) => TextCentered(text, y, scale, color);

    public int MeasureText(string text, int scale) => (int)MathF.Ceiling(target.MeasureText(text, scale) / zoom);

    public int TextHeight(int scale) => (int)MathF.Ceiling(target.TextHeight(scale) / zoom);

    private Rectangle Transform(Rectangle rectangle)
    {
        var left = area.X + (int)MathF.Floor(rectangle.Left * zoom);
        var top = area.Y + (int)MathF.Floor(rectangle.Top * zoom);
        var right = area.X + (int)MathF.Floor(rectangle.Right * zoom);
        var bottom = area.Y + (int)MathF.Floor(rectangle.Bottom * zoom);
        return new Rectangle(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
    }
}
