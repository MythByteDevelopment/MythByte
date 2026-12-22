using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace MythByte.MapEditor.Ui;

public static class DialogFrame
{
    public const int Padding = 24;
    public const int ButtonHeight = 36;

    public static Rectangle Begin(UiContext ui, Point windowSize, string title, int width, int height)
    {
        ui.Canvas.Fill(new Rectangle(0, 0, windowSize.X, windowSize.Y), Color.Black * 0.6f);
        var area = new Rectangle((windowSize.X - width) / 2, (windowSize.Y - height) / 2, width, height);
        ui.Panel(area);
        ui.Label(title, area.X + Padding, area.Y + Padding, scale: 3, maxWidth: width - Padding * 2);
        return new Rectangle(area.X + Padding, area.Y + Padding + 44, width - Padding * 2, height - Padding * 2 - 44);
    }

    public static bool Cancelled(UiContext ui) => ui.Keyboard.IsKeyPressed(Keys.Escape);

    public static bool Confirmed(UiContext ui) => ui.Keyboard.IsKeyPressed(Keys.Enter);

    public static Rectangle ButtonArea(Rectangle content, int index, int count)
    {
        var width = (content.Width - (count - 1) * 12) / count;
        return new Rectangle(content.X + index * (width + 12), content.Bottom - ButtonHeight, width, ButtonHeight);
    }
}
