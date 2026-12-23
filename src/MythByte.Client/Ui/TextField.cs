using Microsoft.Xna.Framework;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;

namespace MythByte.Client.Ui;

public class TextField(string labelText, int maxLength, bool masked = false)
{
    public const int Height = 72;
    private const int TextScale = 5;
    private const int Padding = 20;
    private const char Backspace = '\b';

    public string LabelText { get; } = labelText;
    public int MaxLength { get; } = maxLength;
    public bool Masked { get; } = masked;
    public string Value { get; set; } = string.Empty;

    public void Type(string typed)
    {
        foreach (var character in typed)
        {
            if (character == Backspace)
            {
                if (Value.Length > 0)
                    Value = Value[..^1];
                continue;
            }

            if (char.IsControl(character) || Value.Length >= MaxLength)
                continue;

            Value += character;
        }
    }

    public void Draw(ICanvas canvas, ILocalizer texts, Rectangle area, bool focused, bool caretVisible)
    {
        canvas.Text(texts.Get(LabelText), new Vector2(area.X, area.Y - PixelFont.MeasureHeight(4) - 12), 4, focused ? Palette.Parchment : Palette.Stone);
        canvas.Fill(area, focused ? Palette.Parchment : Palette.Stone);
        canvas.Fill(new Rectangle(area.X + 4, area.Y + 4, area.Width - 8, area.Height - 8), Palette.Iron);

        var maxCharacters = (area.Width - Padding * 2) / ((PixelFont.GlyphWidth + PixelFont.Spacing) * TextScale) - 1;
        var shown = Masked ? new string('*', Value.Length) : Value;
        if (shown.Length > maxCharacters)
            shown = shown[^maxCharacters..];

        var textY = area.Y + (area.Height - PixelFont.MeasureHeight(TextScale)) / 2;
        canvas.Text(shown, new Vector2(area.X + Padding, textY), TextScale, Palette.Parchment);

        if (!focused || !caretVisible)
            return;

        var caretX = area.X + Padding + PixelFont.MeasureWidth(shown, TextScale) + (shown.Length > 0 ? TextScale : 0);
        canvas.Fill(new Rectangle(caretX, textY, TextScale, PixelFont.MeasureHeight(TextScale)), Palette.Parchment);
    }
}
