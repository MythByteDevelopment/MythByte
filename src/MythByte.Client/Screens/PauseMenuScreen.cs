using Microsoft.Xna.Framework;
using MythByte.Client.Connections;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Client.World;

namespace MythByte.Client.Screens;

public class PauseMenuScreen(IScreenManager screens, IScreenFactory factory, IButtonPrompts prompts, IGameConnection connection, IAuthSession session, ILocalizer texts, IWorldScene scene) : IScreen
{
    private const int PanelWidth = 800;
    private const int TextScale = 2;
    private const int ItemSpacing = 100;
    private static readonly ButtonPrompt[] Prompts = [new(UiTexts.KeyEnter, GameAction.Confirm, UiTexts.PromptChoose), new(UiTexts.KeyEscape, GameAction.Back, UiTexts.PromptResume)];

    public IReadOnlyList<string> Items { get; } = session.IsLoggedIn
        ? [UiTexts.PauseResume, UiTexts.PauseReportBug, UiTexts.PauseTitleScreen, UiTexts.PauseQuit]
        : [UiTexts.PauseResume, UiTexts.PauseTitleScreen, UiTexts.PauseQuit];

    public int SelectedIndex { get; private set; }

    public bool IsOverlay => true;

    public void Update(float elapsedSeconds, IInputService input)
    {
        if (input.IsPressed(GameAction.Back))
        {
            screens.Pop();
            return;
        }

        if (input.IsPressed(GameAction.Up))
            SelectedIndex = (SelectedIndex + Items.Count - 1) % Items.Count;
        else if (input.IsPressed(GameAction.Down))
            SelectedIndex = (SelectedIndex + 1) % Items.Count;
        else if (input.IsPressed(GameAction.Confirm))
            Select();
    }

    public void Draw(ICanvas canvas)
    {
        canvas.Fill(new Rectangle(0, 0, canvas.Width, canvas.Height), Color.Black * 0.5f);

        var height = 140 + Items.Count * ItemSpacing;
        var panel = new Rectangle(canvas.Width / 2 - PanelWidth / 2, (canvas.Height - height) / 2, PanelWidth, height);
        canvas.Fill(panel, Palette.Wood);
        canvas.Fill(new Rectangle(panel.X + 8, panel.Y + 8, panel.Width - 16, panel.Height - 16), Palette.Background);

        for (var index = 0; index < Items.Count; index++)
        {
            var y = panel.Y + 80 + index * ItemSpacing;
            var color = index == SelectedIndex ? Palette.Parchment : Palette.Stone;
            if (index == SelectedIndex)
                canvas.Text(">", new Vector2(panel.X + 72, y), TextScale, color);
            canvas.Text(texts.Get(Items[index]), new Vector2(panel.X + 144, y), TextScale, color);
        }

        prompts.DrawCentered(canvas, Prompts, panel.Bottom - 90);
    }

    private void Select()
    {
        switch (Items[SelectedIndex])
        {
            case UiTexts.PauseResume:
                screens.Pop();
                break;
            case UiTexts.PauseReportBug:
                screens.Push(factory.CreateBugReport(scene));
                break;
            case UiTexts.PauseTitleScreen:
                connection.Disconnect();
                screens.Replace(factory.CreateTitle());
                break;
            default:
                screens.RequestExit();
                break;
        }
    }
}
