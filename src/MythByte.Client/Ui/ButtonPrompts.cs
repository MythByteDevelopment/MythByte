using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;

namespace MythByte.Client.Ui;

public class ButtonPrompts(IInputService input, InputMap map, ILocalizer texts) : IButtonPrompts
{
    public const int Height = IconPixels * PixelSize;
    private const int IconPixels = 11;
    private const int PixelSize = 6;
    private const int SymbolInset = 2;
    private const int TextScale = 2;
    private const int KeyBorder = 4;
    private const int KeyPadding = 14;
    private const int LabelGap = 14;
    private const int PromptGap = 44;

    private static readonly int[] DiscWidths = [5, 7, 9, 11, 11, 11, 11, 11, 9, 7, 5];

    private static readonly string[] Cross = ["#.....#", ".#...#.", "..#.#..", "...#...", "..#.#..", ".#...#.", "#.....#"];
    private static readonly string[] Circle = ["..###..", ".#...#.", "#.....#", "#.....#", "#.....#", ".#...#.", "..###.."];
    private static readonly string[] Square = ["#######", "#.....#", "#.....#", "#.....#", "#.....#", "#.....#", "#######"];
    private static readonly string[] Triangle = ["...#...", "...#...", "..#.#..", "..#.#..", ".#...#.", ".#...#.", "#######"];

    public void Draw(ICanvas canvas, IReadOnlyList<ButtonPrompt> prompts, int x, int y)
    {
        foreach (var prompt in prompts)
        {
            DrawIcon(canvas, prompt, x, y);
            x += IconWidth(canvas, prompt) + LabelGap;
            var label = texts.Get(prompt.LabelText);
            canvas.Text(label, new Vector2(x, TextY(canvas, y)), TextScale, Palette.Parchment);
            x += canvas.MeasureText(label, TextScale) + PromptGap;
        }
    }

    public void DrawCentered(ICanvas canvas, IReadOnlyList<ButtonPrompt> prompts, int y) =>
        Draw(canvas, prompts, (canvas.Width - Measure(canvas, prompts)) / 2, y);

    private static int TextY(ICanvas canvas, int y) => y + (Height - canvas.TextHeight(TextScale)) / 2 - KeyBorder;

    private int Measure(ICanvas canvas, IReadOnlyList<ButtonPrompt> prompts) =>
        prompts.Sum(prompt => IconWidth(canvas, prompt) + LabelGap + canvas.MeasureText(texts.Get(prompt.LabelText), TextScale))
        + Math.Max(0, prompts.Count - 1) * PromptGap;

    private int IconWidth(ICanvas canvas, ButtonPrompt prompt) =>
        ButtonFor(prompt) is { } button && (IsDPad(button) || IsFaceButton(button))
            ? Height
            : canvas.MeasureText(IconText(prompt), TextScale) + KeyPadding * 2;

    private void DrawIcon(ICanvas canvas, ButtonPrompt prompt, int x, int y)
    {
        if (ButtonFor(prompt) is { } button)
        {
            if (IsDPad(button))
            {
                canvas.Fill(new Rectangle(x + 4 * PixelSize, y, 3 * PixelSize, Height), Palette.Parchment);
                canvas.Fill(new Rectangle(x, y + 4 * PixelSize, Height, 3 * PixelSize), Palette.Parchment);
                canvas.Fill(new Rectangle(x + 5 * PixelSize, y + 5 * PixelSize, PixelSize, PixelSize), Palette.Iron);
                return;
            }

            if (IsFaceButton(button))
            {
                for (var row = 0; row < DiscWidths.Length; row++)
                {
                    var width = DiscWidths[row];
                    canvas.Fill(new Rectangle(x + (IconPixels - width) / 2 * PixelSize, y + row * PixelSize, width * PixelSize, PixelSize), input.Controller == ControllerType.PlayStation ? PlayStationColor(button) : XboxColor(button));
                }

                if (input.Controller == ControllerType.PlayStation)
                    DrawSymbol(canvas, SymbolFor(button), x + SymbolInset * PixelSize, y + SymbolInset * PixelSize);
                else
                    canvas.Text(button.ToString(), new Vector2(x + (Height - canvas.MeasureText(button.ToString(), TextScale)) / 2, y + (Height - canvas.TextHeight(TextScale)) / 2), TextScale, Palette.Parchment);
                return;
            }
        }

        var area = new Rectangle(x, y, IconWidth(canvas, prompt), Height);
        canvas.Fill(area, Palette.Stone);
        canvas.Fill(new Rectangle(area.X + KeyBorder, area.Y + KeyBorder, area.Width - KeyBorder * 2, area.Height - KeyBorder * 2), Palette.Iron);
        canvas.Text(IconText(prompt), new Vector2(x + KeyPadding, TextY(canvas, y)), TextScale, Palette.Parchment);
    }

    private static void DrawSymbol(ICanvas canvas, string[] symbol, int x, int y)
    {
        for (var row = 0; row < symbol.Length; row++)
        {
            for (var column = 0; column < symbol[row].Length; column++)
            {
                if (symbol[row][column] == '#')
                    canvas.Fill(new Rectangle(x + column * PixelSize, y + row * PixelSize, PixelSize, PixelSize), Palette.Parchment);
            }
        }
    }

    private Buttons? ButtonFor(ButtonPrompt prompt) =>
        input.ActiveDevice == InputDevice.GamePad && map.ButtonBindings.TryGetValue(prompt.Action, out var buttons) && buttons.Length > 0
            ? buttons[0]
            : null;

    private string IconText(ButtonPrompt prompt) => ButtonFor(prompt)?.ToString() ?? texts.Get(prompt.KeyText);

    private static bool IsDPad(Buttons button) =>
        button is Buttons.DPadUp or Buttons.DPadDown or Buttons.DPadLeft or Buttons.DPadRight;

    private static bool IsFaceButton(Buttons button) =>
        button is Buttons.A or Buttons.B or Buttons.X or Buttons.Y;

    private static Color XboxColor(Buttons button) => button switch
    {
        Buttons.A => Palette.Moss,
        Buttons.B => Palette.FadedRed,
        Buttons.X => Palette.FadedBlue,
        Buttons.Y => Palette.Wood,
        _ => throw new ArgumentOutOfRangeException(nameof(button), button, null)
    };

    private static Color PlayStationColor(Buttons button) => button switch
    {
        Buttons.A => Palette.FadedBlue,
        Buttons.B => Palette.FadedRed,
        Buttons.X => Palette.Wood,
        Buttons.Y => Palette.Moss,
        _ => throw new ArgumentOutOfRangeException(nameof(button), button, null)
    };

    private static string[] SymbolFor(Buttons button) => button switch
    {
        Buttons.A => Cross,
        Buttons.B => Circle,
        Buttons.X => Square,
        Buttons.Y => Triangle,
        _ => throw new ArgumentOutOfRangeException(nameof(button), button, null)
    };
}
