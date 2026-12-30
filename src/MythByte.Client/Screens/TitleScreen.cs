using Microsoft.Xna.Framework;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;
using MythByte.Client.Ui;
using MythByte.Shared.Versioning;

namespace MythByte.Client.Screens;

public class TitleScreen(IScreenManager screens, IScreenFactory factory, IButtonPrompts prompts, ILocalizer texts) : IScreen
{
    private static readonly ButtonPrompt[] StartPrompts = [new(UiTexts.KeyEnter, GameAction.Confirm, UiTexts.PromptStart)];
    private static readonly ButtonPrompt[] QuitPrompts = [new(UiTexts.KeyEscape, GameAction.Back, UiTexts.PromptQuit)];

    private readonly string _version = AppVersion.Of(typeof(TitleScreen).Assembly);
    private float _time;

    public bool IsOverlay => false;

    public void Update(float elapsedSeconds, IInputService input)
    {
        _time += elapsedSeconds;

        if (input.IsPressed(GameAction.Confirm))
            screens.Replace(factory.CreateLogin());
        else if (input.IsPressed(GameAction.Back))
            screens.RequestExit();
    }

    public void Draw(ICanvas canvas)
    {
        canvas.Fill(new Rectangle(0, 0, canvas.Width, canvas.Height), Palette.Background);
        canvas.Fill(new Rectangle(0, 300, canvas.Width, 8), Palette.Wood);
        canvas.Fill(new Rectangle(0, 560, canvas.Width, 8), Palette.Wood);
        canvas.TitleCentered(texts.Get(UiTexts.GameName), 332, 8, Palette.Parchment);

        if ((int)(_time * 2) % 2 == 0)
            prompts.DrawCentered(canvas, StartPrompts, 720);

        prompts.Draw(canvas, QuitPrompts, 32, canvas.Height - ButtonPrompts.Height - 16);

        var version = texts.Get(UiTexts.GameVersion, ("version", _version));
        var versionX = canvas.Width - canvas.MeasureText(version, 2) - 32;
        canvas.Text(version, new Vector2(versionX, canvas.Height - canvas.TextHeight(2) - 32), 2, Palette.Stone);
    }
}
