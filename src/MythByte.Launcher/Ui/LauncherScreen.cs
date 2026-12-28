using System.Globalization;
using Microsoft.Xna.Framework;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;
using MythByte.Client.Ui;
using MythByte.Launcher.Updates;
using MythByte.Shared.Versioning;

namespace MythByte.Launcher.Ui;

public class LauncherScreen(ILauncherSession session, IButtonPrompts prompts)
{
    private const int TextScale = 6;
    private const int SmallScale = 4;
    private const int LineHeight = 60;
    private const int ButtonY = 740;
    private const int ButtonWidth = 480;
    private const int ButtonHeight = 96;
    private const int ButtonGap = 48;
    private const int BarWidth = 1400;
    private const int BarHeight = 48;
    private const double BytesPerMegabyte = 1024 * 1024;

    private static readonly ButtonPrompt[] Prompts = [new(UiTexts.KeyEnter, GameAction.Confirm, UiTexts.PromptChoose)];

    private readonly string _version = "Launcher v" + AppVersion.Of(typeof(LauncherScreen).Assembly);
    private LauncherPhase _phase;

    public event Action? CloseRequested;

    public int SelectedIndex { get; private set; }

    public IReadOnlyList<LauncherButton> Buttons => ButtonsFor(session.State);

    public void Update(IInputService input, Point? click)
    {
        var state = session.State;
        if (state.Phase == LauncherPhase.Finished)
        {
            CloseRequested?.Invoke();
            return;
        }

        if (state.Phase != _phase)
        {
            _phase = state.Phase;
            SelectedIndex = 0;
        }

        var buttons = ButtonsFor(state);
        if (buttons.Count == 0)
            return;

        if (click is { } point)
        {
            for (var index = 0; index < buttons.Count; index++)
            {
                if (ButtonArea(index, buttons.Count).Contains(point))
                {
                    Choose(buttons[index]);
                    return;
                }
            }
        }

        if (input.IsPressed(GameAction.Left) || input.IsPressed(GameAction.Up))
            SelectedIndex = (SelectedIndex + buttons.Count - 1) % buttons.Count;
        else if (input.IsPressed(GameAction.Right) || input.IsPressed(GameAction.Down))
            SelectedIndex = (SelectedIndex + 1) % buttons.Count;
        else if (input.IsPressed(GameAction.Confirm))
            Choose(buttons[SelectedIndex]);
        else if (input.IsPressed(GameAction.Back))
            Choose(buttons[^1]);
    }

    public void Draw(ICanvas canvas)
    {
        var state = session.State;
        canvas.Fill(new Rectangle(0, 0, canvas.Width, canvas.Height), Palette.Background);
        canvas.Fill(new Rectangle(0, 80, canvas.Width, 8), Palette.Wood);
        canvas.Fill(new Rectangle(0, 300, canvas.Width, 8), Palette.Wood);
        canvas.TextCentered("MythByte", 116, 22, Palette.Parchment);
        canvas.TextCentered(VersionText(state), 352, TextScale, Palette.Stone);

        var lines = TextWrap.Lines(state.Message, (canvas.Width - 200) / ((PixelFont.GlyphWidth + PixelFont.Spacing) * TextScale));
        for (var index = 0; index < lines.Count; index++)
            canvas.TextCentered(lines[index], 456 + index * LineHeight, TextScale, state.Phase == LauncherPhase.Stopped ? Palette.FadedRed : Palette.Parchment);

        if (state.Phase == LauncherPhase.Downloading)
            DrawProgress(canvas, state);

        DrawButtons(canvas, ButtonsFor(state));
        canvas.Text(_version, new Vector2(canvas.Width - PixelFont.MeasureWidth(_version, SmallScale) - 32, canvas.Height - PixelFont.MeasureHeight(SmallScale) - 32), SmallScale, Palette.Stone);
    }

    public static Rectangle ButtonArea(int index, int count)
    {
        var width = count * ButtonWidth + (count - 1) * ButtonGap;
        return new Rectangle((VirtualScreen.Width - width) / 2 + index * (ButtonWidth + ButtonGap), ButtonY, ButtonWidth, ButtonHeight);
    }

    private static IReadOnlyList<LauncherButton> ButtonsFor(LauncherState state)
    {
        if (state.CanCancel)
            return [LauncherButton.Cancel];
        if (state.Phase != LauncherPhase.Stopped)
            return [];

        return state.InstalledVersion is null
            ? [LauncherButton.TryAgain, LauncherButton.Quit]
            : [LauncherButton.TryAgain, LauncherButton.Play, LauncherButton.Quit];
    }

    private static string VersionText(LauncherState state) => (state.InstalledVersion, state.NewVersion) switch
    {
        (null, null) => string.Empty,
        (null, { } latest) => $"New version v{latest}",
        ({ } installed, null) => $"Installed v{installed}",
        ({ } installed, { } latest) => $"Installed v{installed}   New v{latest}"
    };

    private static string LabelOf(LauncherButton button) => button switch
    {
        LauncherButton.Cancel => "Cancel",
        LauncherButton.TryAgain => "Try again",
        LauncherButton.Play => "Play",
        LauncherButton.Quit => "Quit",
        _ => throw new ArgumentOutOfRangeException(nameof(button), button, null)
    };

    private static void DrawProgress(ICanvas canvas, LauncherState state)
    {
        var bar = new Rectangle((canvas.Width - BarWidth) / 2, 544, BarWidth, BarHeight);
        canvas.Fill(bar, Palette.Wood);
        canvas.Fill(new Rectangle(bar.X + 6, bar.Y + 6, bar.Width - 12, bar.Height - 12), Palette.Iron);
        canvas.Fill(new Rectangle(bar.X + 6, bar.Y + 6, (int)((bar.Width - 12) * state.Progress), bar.Height - 12), Palette.Moss);

        var text = string.Create(CultureInfo.InvariantCulture, $"{state.DownloadedBytes / BytesPerMegabyte:0.0} / {state.TotalBytes / BytesPerMegabyte:0.0} MB");
        canvas.TextCentered(text, bar.Bottom + 28, SmallScale, Palette.Stone);
    }

    private void DrawButtons(ICanvas canvas, IReadOnlyList<LauncherButton> buttons)
    {
        for (var index = 0; index < buttons.Count; index++)
        {
            var area = ButtonArea(index, buttons.Count);
            var selected = index == SelectedIndex;
            var label = LabelOf(buttons[index]);
            canvas.Fill(area, selected ? Palette.Parchment : Palette.Stone);
            canvas.Fill(new Rectangle(area.X + 6, area.Y + 6, area.Width - 12, area.Height - 12), selected ? Palette.Wood : Palette.Iron);
            canvas.Text(label, new Vector2(area.Center.X - PixelFont.MeasureWidth(label, TextScale) / 2, area.Center.Y - PixelFont.MeasureHeight(TextScale) / 2), TextScale, Palette.Parchment);
        }

        if (buttons.Count > 0)
            prompts.Draw(canvas, Prompts, 32, canvas.Height - ButtonPrompts.IconSize * SmallScale - 32, SmallScale);
    }

    private void Choose(LauncherButton button)
    {
        switch (button)
        {
            case LauncherButton.Cancel:
                session.Cancel();
                break;
            case LauncherButton.TryAgain:
                session.Start();
                break;
            case LauncherButton.Play:
                session.Play();
                break;
            case LauncherButton.Quit:
                CloseRequested?.Invoke();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(button), button, null);
        }
    }
}
