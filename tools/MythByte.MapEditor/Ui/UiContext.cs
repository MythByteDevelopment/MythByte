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
    private const int LineHeight = 20;

    private string? _focusedField;
    private TextField? _editor;
    private string? _touchedField;
    private string? _nextField;

    public IEditorCanvas Canvas { get; set; } = null!;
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

    public void Focus(string id, string value, int maxLength = MaxTextLength)
    {
        _focusedField = id;
        _editor = new TextField(id, maxLength) { Value = value };
    }

    public void Blur()
    {
        _focusedField = null;
        _editor = null;
    }

    public void Panel(Rectangle area)
    {
        Canvas.Fill(area, Theme.Border);
        Canvas.Fill(new Rectangle(area.X + 1, area.Y + 1, area.Width - 2, area.Height - 2), Theme.Panel);
    }

    public void Outline(Rectangle area, int thickness, Color color)
    {
        Canvas.Fill(new Rectangle(area.X, area.Y, area.Width, thickness), color);
        Canvas.Fill(new Rectangle(area.X, area.Bottom - thickness, area.Width, thickness), color);
        Canvas.Fill(new Rectangle(area.X, area.Y, thickness, area.Height), color);
        Canvas.Fill(new Rectangle(area.Right - thickness, area.Y, thickness, area.Height), color);
    }

    public void Label(string text, int x, int y, Color? color = null, int maxWidth = int.MaxValue, int scale = TextScale) =>
        Canvas.Text(EditorFont.Shorten(text, maxWidth, scale), new Vector2(x, y), scale, color ?? Theme.Text);

    public bool Button(string text, Rectangle area, bool active = false, bool enabled = true)
    {
        var over = enabled && IsOver(area);
        Canvas.Fill(area, active ? Theme.Accent : over ? Theme.ControlHover : Theme.Control);
        var label = EditorFont.Shorten(text, area.Width - 8, TextScale);
        var x = area.X + (area.Width - EditorFont.MeasureWidth(label, TextScale)) / 2;
        var y = area.Y + (area.Height - EditorFont.MeasureHeight(TextScale)) / 2;
        Canvas.Text(label, new Vector2(x, y), TextScale, enabled ? Theme.Text : Theme.TextMuted);
        return enabled && Clicked(area);
    }

    public bool IconButton(string icon, string tooltip, Rectangle area, bool active = false, bool enabled = true)
    {
        var over = IsOver(area);
        if (active || (over && enabled))
            Canvas.Fill(area, active ? Theme.Accent : Theme.ControlHover);
        if (over)
            Tooltip = tooltip;

        var iconArea = new Rectangle(area.X + (area.Width - Icons.Size) / 2, area.Y + (area.Height - Icons.Size) / 2, Icons.Size, Icons.Size);
        Canvas.Icon(icon, iconArea, enabled ? Theme.Text : Theme.TextMuted);
        return enabled && Clicked(area);
    }

    public bool Row(string text, Rectangle area, bool active, int indent = 0)
    {
        if (active || IsOver(area))
            Canvas.Fill(area, active ? Theme.Accent : Theme.Control);

        Label(text, area.X + 8 + indent, area.Y + (area.Height - EditorFont.MeasureHeight(TextScale)) / 2, maxWidth: area.Width - 16 - indent);
        return Clicked(area);
    }

    public string? TextInput(string id, string value, Rectangle area, string? next = null, bool masked = false)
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

        Canvas.Fill(area, focused ? Theme.Accent : Theme.Border);
        Canvas.Fill(new Rectangle(area.X + 1, area.Y + 1, area.Width - 2, area.Height - 2), Theme.Control);
        var text = focused ? _editor!.Value : committed ?? value;
        var shown = (masked ? new string('*', text.Length) : text) + (focused ? "|" : string.Empty);
        if (focused)
            shown = EditorFont.EndThatFits(shown, area.Width - 16, TextScale);

        Label(shown, area.X + 8, area.Y + (area.Height - EditorFont.MeasureHeight(TextScale)) / 2, maxWidth: area.Width - 16);
        return committed == value ? null : committed;
    }

    public string TextArea(string id, string value, Rectangle area, int maxLength, string placeholder = "")
    {
        var focused = _focusedField == id && _editor is not null;
        if (Enabled && Clicked(area) && !focused)
        {
            Focus(id, value, maxLength);
            focused = true;
        }

        if (focused)
        {
            _touchedField = id;
            if (Enabled)
                _editor!.Type(keyboard.TypedText);
            value = _editor!.Value;
            if (Enabled && ((mouse.LeftPressed && !area.Contains(mouse.Position)) || keyboard.IsKeyPressed(Keys.Escape)))
            {
                Blur();
                focused = false;
            }
        }

        Canvas.Fill(area, focused ? Theme.Accent : Theme.Border);
        Canvas.Fill(new Rectangle(area.X + 1, area.Y + 1, area.Width - 2, area.Height - 2), Theme.Control);
        if (!focused && value.Length == 0)
        {
            Label(placeholder, area.X + 8, area.Y + 8, Theme.TextMuted, area.Width - 16);
            return value;
        }

        var lines = TextWrap.TypedLines(focused ? value + "|" : value, area.Width - 16, part => EditorFont.MeasureWidth(part, TextScale));
        var visible = Math.Max(1, (area.Height - 12) / LineHeight);
        var shown = focused ? lines.TakeLast(visible) : lines.Take(visible);
        foreach (var (index, line) in shown.Index())
            Label(line, area.X + 8, area.Y + 8 + index * LineHeight);

        return value;
    }

    public string? EditedValue(string id) => _focusedField == id ? _editor?.Value : null;
}
