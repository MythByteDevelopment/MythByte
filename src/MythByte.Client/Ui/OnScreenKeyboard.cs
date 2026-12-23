using Microsoft.Xna.Framework;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;

namespace MythByte.Client.Ui;

public class OnScreenKeyboard(ILocalizer texts)
{
    private const int CellWidth = 100;
    private const int CellHeight = 84;
    private const int CellGap = 8;
    private const int KeyScale = 5;
    private const int CommandScale = 4;
    private const int PanelY = 340;
    private const int PanelPadding = 30;
    private const int FieldOffset = 76;

    private static readonly string[] Rows =
    [
        "1234567890!?#$%&*",
        "qwertyuiop+=/\\|~^",
        "asdfghjkl-()[]{}<",
        "zxcvbnm.@_>,:;'\"`"
    ];

    private static readonly (Command Command, int Start, int Width)[] Commands =
    [
        (Command.Shift, 0, 4),
        (Command.Space, 4, 5),
        (Command.Delete, 9, 4),
        (Command.Done, 13, 4)
    ];

    private static readonly ButtonPrompt[] Prompts =
    [
        new(UiTexts.KeyArrows, GameAction.Up, UiTexts.PromptMove),
        new(UiTexts.KeyEnter, GameAction.Confirm, UiTexts.PromptChoose),
        new(UiTexts.KeyBackspace, GameAction.Erase, UiTexts.PromptDelete),
        new(UiTexts.KeyShift, GameAction.Shift, UiTexts.PromptSwitchCase),
        new(UiTexts.KeyEscape, GameAction.Back, UiTexts.PromptClose)
    ];

    private int _row;
    private int _column;

    public TextField? Field { get; private set; }
    public bool IsOpen => Field is not null;
    public bool UpperCase { get; private set; }

    public string FocusedKey => _row < Rows.Length ? KeyText(_row, _column) : CommandAt(_column).Command.ToString();

    public void Open(TextField field)
    {
        Field = field;
        UpperCase = false;
        _row = 1;
        _column = 0;
    }

    public void Close() => Field = null;

    public bool Update(IInputService input)
    {
        if (Field is null)
            return false;

        if (input.IsGamePadPressed(GameAction.Back))
            Close();
        else if (input.IsGamePadPressed(GameAction.Erase))
            Field.Type("\b");
        else if (input.IsGamePadPressed(GameAction.Shift))
            UpperCase = !UpperCase;
        else if (input.IsGamePadPressed(GameAction.Up))
            MoveRow(-1);
        else if (input.IsGamePadPressed(GameAction.Down))
            MoveRow(1);
        else if (input.IsGamePadPressed(GameAction.Left))
            MoveColumn(-1);
        else if (input.IsGamePadPressed(GameAction.Right))
            MoveColumn(1);
        else if (input.IsGamePadPressed(GameAction.Confirm))
            return Choose(Field);

        return false;
    }

    public void Draw(ICanvas canvas, IButtonPrompts prompts, bool caretVisible)
    {
        if (Field is null)
            return;

        canvas.Fill(new Rectangle(0, 0, canvas.Width, canvas.Height), Color.Black * 0.7f);

        var keysWidth = Rows[0].Length * CellWidth;
        var left = (canvas.Width - keysWidth) / 2;
        var keysY = PanelY + FieldOffset + TextField.Height + PanelPadding;
        var panel = new Rectangle(left - PanelPadding, PanelY, keysWidth + PanelPadding * 2, keysY - PanelY + (Rows.Length + 1) * CellHeight + PanelPadding);
        canvas.Fill(panel, Palette.Wood);
        canvas.Fill(new Rectangle(panel.X + 8, panel.Y + 8, panel.Width - 16, panel.Height - 16), Palette.Background);

        Field.Draw(canvas, texts, new Rectangle(left, PanelY + FieldOffset, keysWidth - CellGap, TextField.Height), true, caretVisible);

        for (var row = 0; row < Rows.Length; row++)
        {
            for (var column = 0; column < Rows[row].Length; column++)
                DrawKey(canvas, CellArea(left, keysY, row, column, 1), KeyText(row, column), KeyScale, row == _row && column == _column, false);
        }

        foreach (var (command, start, width) in Commands)
        {
            var focused = _row == Rows.Length && CommandAt(_column).Command == command;
            DrawKey(canvas, CellArea(left, keysY, Rows.Length, start, width), CommandText(command), CommandScale, focused, command == Command.Shift && UpperCase);
        }

        prompts.DrawCentered(canvas, Prompts, canvas.Height - ButtonPrompts.IconSize * 4 - 32, 4);
    }

    private static Rectangle CellArea(int left, int top, int row, int column, int width) =>
        new(left + column * CellWidth, top + row * CellHeight, width * CellWidth - CellGap, CellHeight - CellGap);

    private static void DrawKey(ICanvas canvas, Rectangle area, string text, int scale, bool focused, bool active)
    {
        canvas.Fill(area, focused ? Palette.Parchment : active ? Palette.Moss : Palette.Iron);
        var position = new Vector2(
            area.X + (area.Width - PixelFont.MeasureWidth(text, scale)) / 2,
            area.Y + (area.Height - PixelFont.MeasureHeight(scale)) / 2);
        canvas.Text(text, position, scale, focused ? Palette.Background : Palette.Parchment);
    }

    private void MoveRow(int delta) => _row = (_row + delta + Rows.Length + 1) % (Rows.Length + 1);

    private void MoveColumn(int delta)
    {
        if (_row < Rows.Length)
        {
            _column = (_column + delta + Rows[_row].Length) % Rows[_row].Length;
            return;
        }

        var index = Array.IndexOf(Commands, CommandAt(_column));
        _column = Commands[(index + delta + Commands.Length) % Commands.Length].Start;
    }

    private bool Choose(TextField field)
    {
        if (_row < Rows.Length)
        {
            field.Type(KeyText(_row, _column));
            return false;
        }

        switch (CommandAt(_column).Command)
        {
            case Command.Shift:
                UpperCase = !UpperCase;
                return false;
            case Command.Space:
                field.Type(" ");
                return false;
            case Command.Delete:
                field.Type("\b");
                return false;
            default:
                Close();
                return true;
        }
    }

    private string KeyText(int row, int column)
    {
        var key = Rows[row][column];
        return (UpperCase ? char.ToUpperInvariant(key) : key).ToString();
    }

    private string CommandText(Command command) => texts.Get(command switch
    {
        Command.Shift => UpperCase ? UiTexts.KeyboardUpperCase : UiTexts.KeyboardLowerCase,
        Command.Space => UiTexts.KeyboardSpace,
        Command.Delete => UiTexts.KeyboardDelete,
        Command.Done => UiTexts.KeyboardDone,
        _ => throw new ArgumentOutOfRangeException(nameof(command), command, null)
    });

    private static (Command Command, int Start, int Width) CommandAt(int column) =>
        Commands.Last(command => command.Start <= column);

    private enum Command
    {
        Shift,
        Space,
        Delete,
        Done
    }
}
