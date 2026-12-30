using Microsoft.Xna.Framework;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;
using MythByte.Client.Ui;
using MythByte.Client.Updates;

namespace MythByte.Client.Screens;

public class UpdateScreen(IScreenManager screens, IScreenFactory factory, ILauncherStarter launcher, IButtonPrompts prompts, ILocalizer texts, string reason) : IScreen
{
    private const int TextScale = 2;
    private const int LineHeight = 72;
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
        canvas.Fill(new Rectangle(0, 156, canvas.Width, 6), Palette.Wood);
        canvas.TitleCentered(texts.Get(UiTexts.UpdateTitle), 40, 4, Palette.Parchment);

        var lines = TextWrap.Lines(Message, canvas.Width - 200, line => canvas.MeasureText(line, TextScale));
        for (var index = 0; index < lines.Count; index++)
            canvas.TextCentered(lines[index], 300 + index * LineHeight, TextScale, Palette.Parchment);

        for (var index = 0; index < Items.Count; index++)
        {
            var selected = index == SelectedIndex;
            var color = selected ? Palette.Parchment : Palette.Stone;
            var position = new Vector2(canvas.Width / 2 - 240, 620 + index * 88);
            if (selected)
                canvas.Text(">", position, TextScale, color);
            canvas.Text(texts.Get(Items[index]), position + new Vector2(72, 0), TextScale, color);
        }

        prompts.DrawCentered(canvas, Prompts, canvas.Height - ButtonPrompts.Height - 16);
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
