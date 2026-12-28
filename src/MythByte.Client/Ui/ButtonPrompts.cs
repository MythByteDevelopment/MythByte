using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;

namespace MythByte.Client.Ui;

public class ButtonPrompts(IInputService input, InputMap map, ILocalizer texts) : IButtonPrompts
{
    public const int IconSize = 11;
    private const int TextInset = 2;
    private const int LabelGap = 3;
    private const int PromptGap = 10;

    private static readonly int[] DiscWidths = [5, 7, 9, 11, 11, 11, 11, 11, 9, 7, 5];

    private static readonly string[] Cross = ["#.....#", ".#...#.", "..#.#..", "...#...", "..#.#..", ".#...#.", "#.....#"];
    private static readonly string[] Circle = ["..###..", ".#...#.", "#.....#", "#.....#", "#.....#", ".#...#.", "..###.."];
    private static readonly string[] Square = ["#######", "#.....#", "#.....#", "#.....#", "#.....#", "#.....#", "#######"];
    private static readonly string[] Triangle = ["...#...", "...#...", "..#.#..", "..#.#..", ".#...#.", ".#...#.", "#######"];

    public void Draw(ICanvas canvas, IReadOnlyList<ButtonPrompt> prompts, int x, int y, int scale)
    {
        foreach (var prompt in prompts)
        {
            DrawIcon(canvas, prompt, x, y, scale);
            x += IconWidth(prompt, scale) + LabelGap * scale;
            var label = texts.Get(prompt.LabelText);
            canvas.Text(label, new Vector2(x, y + TextInset * scale), scale, Palette.Parchment);
            x += PixelFont.MeasureWidth(label, scale) + PromptGap * scale;
        }
    }

    public void DrawCentered(ICanvas canvas, IReadOnlyList<ButtonPrompt> prompts, int y, int scale) =>
        Draw(canvas, prompts, (canvas.Width - Measure(prompts, scale)) / 2, y, scale);

    private int Measure(IReadOnlyList<ButtonPrompt> prompts, int scale) =>
        prompts.Sum(prompt => IconWidth(prompt, scale) + LabelGap * scale + PixelFont.MeasureWidth(texts.Get(prompt.LabelText), scale))
        + Math.Max(0, prompts.Count - 1) * PromptGap * scale;

    private int IconWidth(ButtonPrompt prompt, int scale) =>
        ButtonFor(prompt) is { } button && (IsDPad(button) || IsFaceButton(button))
            ? IconSize * scale
            : PixelFont.MeasureWidth(IconText(prompt), scale) + TextInset * 2 * scale;

    private void DrawIcon(ICanvas canvas, ButtonPrompt prompt, int x, int y, int scale)
    {
        if (ButtonFor(prompt) is { } button)
        {
            if (IsDPad(button))
            {
                canvas.Fill(new Rectangle(x + 4 * scale, y, 3 * scale, IconSize * scale), Palette.Parchment);
                canvas.Fill(new Rectangle(x, y + 4 * scale, IconSize * scale, 3 * scale), Palette.Parchment);
                canvas.Fill(new Rectangle(x + 5 * scale, y + 5 * scale, scale, scale), Palette.Iron);
                return;
            }

            if (IsFaceButton(button))
            {
                for (var row = 0; row < DiscWidths.Length; row++)
                {
                    var width = DiscWidths[row];
                    canvas.Fill(new Rectangle(x + (IconSize - width) / 2 * scale, y + row * scale, width * scale, scale), input.Controller == ControllerType.PlayStation ? PlayStationColor(button) : XboxColor(button));
                }

                if (input.Controller == ControllerType.PlayStation)
                    DrawSymbol(canvas, SymbolFor(button), x + TextInset * scale, y + TextInset * scale, scale);
                else
                    canvas.Text(button.ToString(), new Vector2(x + 3 * scale, y + TextInset * scale), scale, Palette.Parchment);
                return;
            }
        }

        var area = new Rectangle(x, y, IconWidth(prompt, scale), IconSize * scale);
        canvas.Fill(area, Palette.Stone);
        canvas.Fill(new Rectangle(area.X + scale, area.Y + scale, area.Width - scale * 2, area.Height - scale * 2), Palette.Iron);
        canvas.Text(IconText(prompt), new Vector2(x + TextInset * scale, y + TextInset * scale), scale, Palette.Parchment);
    }

    private static void DrawSymbol(ICanvas canvas, string[] symbol, int x, int y, int scale)
    {
        for (var row = 0; row < symbol.Length; row++)
        {
            for (var column = 0; column < symbol[row].Length; column++)
            {
                if (symbol[row][column] == '#')
                    canvas.Fill(new Rectangle(x + column * scale, y + row * scale, scale, scale), Palette.Parchment);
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
