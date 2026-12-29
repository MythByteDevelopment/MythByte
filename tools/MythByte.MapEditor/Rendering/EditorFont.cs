using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MythByte.MapEditor.Rendering;

public static class EditorFont
{
    private const int LogicalHeight = 7;
    private const string Ellipsis = "...";

    private static readonly Lock MeasureLock = new();
    private static readonly FontSystem Texts = Load("Roboto-Regular.ttf");
    private static readonly FontSystem Symbols = Load("EditorIcons.ttf");

    public static int MeasureHeight(int scale) => LogicalHeight * scale;

    public static int MeasureWidth(string text, int scale)
    {
        if (text.Length == 0)
            return 0;

        lock (MeasureLock)
            return (int)MathF.Ceiling(Texts.GetFont(SizeOf(scale)).MeasureString(text).X);
    }

    public static int CharactersThatFit(string text, int width, int scale)
    {
        var fits = 0;
        var tooMany = text.Length + 1;
        while (tooMany - fits > 1)
        {
            var middle = (fits + tooMany) / 2;
            if (MeasureWidth(text[..middle], scale) <= width)
                fits = middle;
            else
                tooMany = middle;
        }

        return fits;
    }

    public static string Shorten(string text, int width, int scale)
    {
        if (MeasureWidth(text, scale) <= width)
            return text;

        var room = width - MeasureWidth(Ellipsis, scale);
        return room <= 0 ? string.Empty : text[..CharactersThatFit(text, room, scale)] + Ellipsis;
    }

    public static string EndThatFits(string text, int width, int scale)
    {
        var start = 0;
        while (start < text.Length && MeasureWidth(text[start..], scale) > width)
            start++;

        return text[start..];
    }

    public static void Draw(SpriteBatch spriteBatch, string text, Vector2 position, int scale, Color color)
    {
        lock (MeasureLock)
        {
            var font = Texts.GetFont(SizeOf(scale));
            var y = position.Y + (MeasureHeight(scale) - font.LineHeight) / 2f;
            font.DrawText(spriteBatch, text, new Vector2(MathF.Round(position.X), MathF.Round(y)), color);
        }
    }

    public static void DrawIcon(SpriteBatch spriteBatch, string icon, Rectangle area, Color color)
    {
        lock (MeasureLock)
        {
            var font = Symbols.GetFont(area.Height);
            var width = font.MeasureString(icon).X;
            var y = area.Y + (area.Height - font.LineHeight) / 2f;
            font.DrawText(spriteBatch, icon, new Vector2(MathF.Round(area.X + (area.Width - width) / 2), MathF.Round(y)), color);
        }
    }

    private static int SizeOf(int scale) => scale switch
    {
        1 => 12,
        2 => 16,
        _ => 8 * scale
    };

    private static FontSystem Load(string file)
    {
        var fonts = new FontSystem();
        fonts.AddFont(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fonts", file)));
        return fonts;
    }
}
