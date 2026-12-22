using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.Client.Rendering;
using MythByte.Client.Ui;
using MythByte.MapEditor.Input;
using MythByte.MapEditor.Rendering;

namespace MythByte.MapEditor.Ui;

public class UiContext(MouseInput mouse, IInputService keyboard)
{
    public const int TextScale = 2;
    public const int RowHeight = 26;

    private const int MaxTextLength = 200;

    private string? _focusedField;
    private TextField? _editor;
    private string? _touchedField;
    private string? _nextField;

    public ICanvas Canvas { get; set; } = null!;
    public bool Enabled { get; set; } = true;
    public MouseInput Mouse => mouse;
    public IInputService Keyboard => keyboard;
    public string? Tooltip { get; private set; }
    public bool HasFocus => _focusedField is not null;

    public bool IsOver(Rectangle area) => Enabled && area.Contains(mouse.Position);

    public bool Clicked(Rectangle area) => IsOver(area) && mouse.LeftPressed;

    public int WheelOver(Rectangle area) => IsOver(area) ? mouse.WheelSteps : 0;

    public void BeginFrame()
    {
        _touchedField = null;
        Tooltip = null;
    }

    public void EndFrame()
    {
        if (_focusedField is not null && _touchedField != _focusedField)
            Blur();
    }

    public void Focus(string id, string value)
    {
        _focusedField = id;
        _editor = new TextField(id, MaxTextLength) { Value = value };
    }

    public void Blur()
    {
        _focusedField = null;
        _editor = null;
    }

    public void Panel(Rectangle area)
    {
        Canvas.Fill(area, Palette.Stone);
        Canvas.Fill(new Rectangle(area.X + 1, area.Y + 1, area.Width - 2, area.Height - 2), Palette.Background);
    }

    public void Outline(Rectangle area, int thickness, Color color)
    {
        Canvas.Fill(new Rectangle(area.X, area.Y, area.Width, thickness), color);
        Canvas.Fill(new Rectangle(area.X, area.Bottom - thickness, area.Width, thickness), color);
        Canvas.Fill(new Rectangle(area.X, area.Y, thickness, area.Height), color);
        Canvas.Fill(new Rectangle(area.Right - thickness, area.Y, thickness, area.Height), color);
    }

    public void Label(string text, int x, int y, Color? color = null, int maxWidth = int.MaxValue, int scale = TextScale) =>
        Canvas.Text(Shorten(text, maxWidth, scale), new Vector2(x, y), scale, color ?? Palette.Parchment);

    public bool Button(string text, Rectangle area, bool active = false, bool enabled = true)
    {
        var over = enabled && IsOver(area);
        Canvas.Fill(area, active ? Palette.Moss : over ? Palette.Wood : Palette.Iron);
        var label = Shorten(text, area.Width - 8, TextScale);
        var x = area.X + (area.Width - PixelFont.MeasureWidth(label, TextScale)) / 2;
        var y = area.Y + (area.Height - PixelFont.MeasureHeight(TextScale)) / 2;
        Canvas.Text(label, new Vector2(x, y), TextScale, enabled ? Palette.Parchment : Palette.Stone);
        return enabled && Clicked(area);
    }

    public bool IconButton(string[] icon, string tooltip, Rectangle area, bool active = false, bool enabled = true)
    {
        var over = IsOver(area);
        if (active || (over && enabled))
            Canvas.Fill(area, active ? Palette.Moss : Palette.Wood);
        if (over)
            Tooltip = tooltip;

        var position = new Point(area.X + (area.Width - Icons.Size * TextScale) / 2, area.Y + (area.Height - Icons.Size * TextScale) / 2);
        Icons.Draw(Canvas, icon, position, TextScale, enabled ? Palette.Parchment : Palette.Stone);
        return enabled && Clicked(area);
    }

    public bool Row(string text, Rectangle area, bool active, int indent = 0)
    {
        if (active || IsOver(area))
            Canvas.Fill(area, active ? Palette.Moss : Palette.Iron);

        Label(text, area.X + 8 + indent, area.Y + (area.Height - PixelFont.MeasureHeight(TextScale)) / 2, maxWidth: area.Width - 16 - indent);
        return Clicked(area);
    }

    public string? TextInput(string id, string value, Rectangle area, string? next = null)
    {
        var focused = _focusedField == id && _editor is not null;
        if (focused)
            _touchedField = id;

        string? committed = null;
        if (focused && Enabled)
        {
            _editor!.Type(keyboard.TypedText);
            var clickedOutside = mouse.LeftPressed && !area.Contains(mouse.Position);

            if (keyboard.IsKeyPressed(Keys.Escape))
            {
                Blur();
                focused = false;
            }
            else if (clickedOutside || keyboard.IsKeyPressed(Keys.Enter) || keyboard.IsKeyPressed(Keys.Tab))
            {
                committed = _editor.Value;
                _nextField = keyboard.IsKeyPressed(Keys.Tab) ? next : null;
                Blur();
                focused = false;
            }
        }

        if (!focused && Enabled && (Clicked(area) || _nextField == id))
        {
            _nextField = null;
            Focus(id, committed ?? value);
            _touchedField = id;
            focused = true;
        }

        Canvas.Fill(area, focused ? Palette.Parchment : Palette.Stone);
        Canvas.Fill(new Rectangle(area.X + 1, area.Y + 1, area.Width - 2, area.Height - 2), Palette.Iron);
        var shown = focused ? _editor!.Value + "_" : committed ?? value;
        var fits = CharactersIn(area.Width - 16, TextScale);
        if (focused && shown.Length > fits)
            shown = shown[^fits..];

        Label(shown, area.X + 8, area.Y + (area.Height - PixelFont.MeasureHeight(TextScale)) / 2, maxWidth: area.Width - 16);
        return committed == value ? null : committed;
    }

    public string? EditedValue(string id) => _focusedField == id ? _editor?.Value : null;

    public static int CharactersIn(int width, int scale) => Math.Max(0, (width + PixelFont.Spacing * scale) / ((PixelFont.GlyphWidth + PixelFont.Spacing) * scale));

    private static string Shorten(string text, int maxWidth, int scale)
    {
        if (PixelFont.MeasureWidth(text, scale) <= maxWidth)
            return text;

        var fits = CharactersIn(maxWidth, scale);
        return fits <= 2 ? text[..Math.Min(text.Length, fits)] : text[..(fits - 2)] + "..";
    }
}
