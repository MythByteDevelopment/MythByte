using Microsoft.Xna.Framework;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;
using MythByte.Client.Ui;
using MythByte.Client.Updates;

namespace MythByte.Client.Screens;

public class UpdateScreen(IScreenManager screens, IScreenFactory factory, ILauncherStarter launcher, IButtonPrompts prompts, ILocalizer texts, string reason) : IScreen
{
    private const int TextScale = 6;
    private const int LineHeight = 64;
    private const string ReleasesUrl = "github.com/MythByteDevelopment/MythByte/releases";

    private static readonly ButtonPrompt[] Prompts = [new(UiTexts.KeyEnter, GameAction.Confirm, UiTexts.PromptChoose), new(UiTexts.KeyEscape, GameAction.Back, UiTexts.PromptTitleScreen)];

    private string _messageText = launcher.IsAvailable ? UiTexts.UpdateLauncherInstalls : UiTexts.UpdateDownloadLauncher;

    public bool IsOverlay => false;
    public int SelectedIndex { get; private set; }
    public IReadOnlyList<string> Items { get; private set; } = launcher.IsAvailable ? [UiTexts.UpdateNow, UiTexts.UpdateTitleScreen] : [UiTexts.UpdateTitleScreen];
    public string Message => texts.Get(_messageText, ("reason", reason), ("url", ReleasesUrl));

    public void Update(float elapsedSeconds, IInputService input)
    {
        if (input.IsPressed(GameAction.Back))
            screens.Replace(factory.CreateTitle());
        else if (input.IsPressed(GameAction.Up))
            SelectedIndex = (SelectedIndex + Items.Count - 1) % Items.Count;
        else if (input.IsPressed(GameAction.Down))
            SelectedIndex = (SelectedIndex + 1) % Items.Count;
        else if (input.IsPressed(GameAction.Confirm))
            Select();
    }

    public void Draw(ICanvas canvas)
    {
        canvas.Fill(new Rectangle(0, 0, canvas.Width, canvas.Height), Palette.Background);
        canvas.Fill(new Rectangle(0, 200, canvas.Width, 6), Palette.Wood);
        canvas.TextCentered(texts.Get(UiTexts.UpdateTitle), 90, 12, Palette.Parchment);

        var lines = TextWrap.Lines(Message, (canvas.Width - 200) / ((PixelFont.GlyphWidth + PixelFont.Spacing) * TextScale));
        for (var index = 0; index < lines.Count; index++)
            canvas.TextCentered(lines[index], 300 + index * LineHeight, TextScale, Palette.Parchment);

        for (var index = 0; index < Items.Count; index++)
        {
            var selected = index == SelectedIndex;
            var label = texts.Get(Items[index]);
            var text = selected ? $"> {label}" : $"  {label}";
            canvas.Text(text, new Vector2(canvas.Width / 2 - 240, 620 + index * 88), TextScale, selected ? Palette.Parchment : Palette.Stone);
        }

        prompts.DrawCentered(canvas, Prompts, canvas.Height - ButtonPrompts.IconSize * 4 - 32, 4);
    }

    private void Select()
    {
        if (Items[SelectedIndex] != UiTexts.UpdateNow)
        {
            screens.Replace(factory.CreateTitle());
            return;
        }

        if (launcher.TryStart())
        {
            screens.RequestExit();
            return;
        }

        Items = [UiTexts.UpdateTitleScreen];
        SelectedIndex = 0;
        _messageText = UiTexts.UpdateLauncherFailed;
    }
}
