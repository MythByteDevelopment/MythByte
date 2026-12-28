using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.Client.Rendering;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;

namespace MythByte.Client.Screens;

public abstract class FormScreen(IScreenManager screens, IScreenFactory factory, IAuthSession session, IButtonPrompts prompts) : IScreen
{
    private const int FirstFieldY = 270;
    private const int FieldSpacing = 120;
    private const int ButtonScale = 6;
    private const int ButtonSpacing = 72;
    private const int FormWidth = 1100;

    private static readonly ButtonPrompt[] Prompts =
    [
        new("Tab", GameAction.Down, "Next"),
        new("Enter", GameAction.Confirm, "Choose"),
        new("Esc", GameAction.Back, "Back")
    ];

    private Task<ApiResponse<AuthResponse>>? _pending;
    private float _time;

    protected IScreenManager Screens { get; } = screens;
    protected IScreenFactory Factory { get; } = factory;

    public bool IsOverlay => false;
    public int FocusIndex { get; protected set; }
    public string? Message { get; protected set; }
    public bool IsBusy => _pending is not null;

    public OnScreenKeyboard Keyboard { get; } = new();

    public abstract string Title { get; }
    public abstract IReadOnlyList<TextField> Fields { get; }
    public abstract IReadOnlyList<string> Buttons { get; }

    protected abstract string BusyText { get; }
    protected abstract void OnButton(int index);
    protected abstract void OnBack();

    private int ItemCount => Fields.Count + Buttons.Count;

    public void Update(float elapsedSeconds, IInputService input)
    {
        _time += elapsedSeconds;

        if (_pending is not null)
        {
            if (_pending.IsCompleted)
                Complete(_pending);
            return;
        }

        if (Keyboard.IsOpen && input.ActiveDevice == InputDevice.GamePad)
        {
            if (Keyboard.Update(input))
                Move(1);
            return;
        }

        Keyboard.Close();

        if (input.IsKeyPressed(Keys.Escape) || input.IsGamePadPressed(GameAction.Back))
        {
            OnBack();
            return;
        }

        if (input.IsKeyPressed(Keys.Tab))
            Move(input.IsKeyDown(Keys.LeftShift) || input.IsKeyDown(Keys.RightShift) ? -1 : 1);
        else if (input.IsKeyPressed(Keys.Down) || input.IsGamePadPressed(GameAction.Down))
            Move(1);
        else if (input.IsKeyPressed(Keys.Up) || input.IsGamePadPressed(GameAction.Up))
            Move(-1);
        else if (input.IsKeyPressed(Keys.Enter))
            Choose();
        else if (input.IsGamePadPressed(GameAction.Confirm))
            ChooseWithGamePad();
        else if (FocusIndex < Fields.Count && !string.IsNullOrEmpty(input.TypedText))
            Fields[FocusIndex].Type(input.TypedText);
    }

    public void Draw(ICanvas canvas)
    {
        canvas.Fill(new Rectangle(0, 0, canvas.Width, canvas.Height), Palette.Background);
        canvas.Fill(new Rectangle(0, 200, canvas.Width, 6), Palette.Wood);
        canvas.TextCentered(Title, 90, 12, Palette.Parchment);

        var left = (canvas.Width - FormWidth) / 2;
        var caretVisible = (int)(_time * 2) % 2 == 0;

        for (var index = 0; index < Fields.Count; index++)
        {
            var area = new Rectangle(left, FirstFieldY + index * FieldSpacing, FormWidth, TextField.Height);
            Fields[index].Draw(canvas, area, index == FocusIndex, caretVisible && !IsBusy);
        }

        var buttonsY = FirstFieldY + Fields.Count * FieldSpacing;
        for (var index = 0; index < Buttons.Count; index++)
        {
            var focused = Fields.Count + index == FocusIndex;
            var color = focused ? Palette.Parchment : Palette.Stone;
            var y = buttonsY + index * ButtonSpacing;
            if (focused)
                canvas.Text(">", new Vector2(left, y), ButtonScale, color);
            canvas.Text(Buttons[index], new Vector2(left + 72, y), ButtonScale, color);
        }

        var status = IsBusy ? BusyText : Message;
        if (!string.IsNullOrEmpty(status))
            canvas.TextCentered(status, buttonsY + Buttons.Count * ButtonSpacing + 24, 4, IsBusy ? Palette.Stone : Palette.FadedRed);

        if (Keyboard.IsOpen)
            Keyboard.Draw(canvas, prompts, caretVisible);
        else
            prompts.DrawCentered(canvas, Prompts, canvas.Height - ButtonPrompts.IconSize * 4 - 32, 4);
    }

    protected void Send(Task<ApiResponse<AuthResponse>> call)
    {
        Message = null;
        _pending = call;
    }

    protected void ShowProblem(string message) => Message = message;

    private void Move(int delta) => FocusIndex = (FocusIndex + delta + ItemCount) % ItemCount;

    private void Choose()
    {
        if (FocusIndex < Fields.Count - 1)
        {
            FocusIndex++;
            return;
        }

        OnButton(FocusIndex < Fields.Count ? 0 : FocusIndex - Fields.Count);
    }

    private void ChooseWithGamePad()
    {
        if (FocusIndex < Fields.Count)
            Keyboard.Open(Fields[FocusIndex]);
        else
            OnButton(FocusIndex - Fields.Count);
    }

    private void Complete(Task<ApiResponse<AuthResponse>> call)
    {
        _pending = null;

        var response = call.IsCompletedSuccessfully
            ? call.Result
            : ApiResponse<AuthResponse>.Fail(AccountMessages.ServerUnreachable);

        if (!response.Succeeded || response.Value is null)
        {
            Message = response.Message ?? AccountMessages.UnexpectedError;
            return;
        }

        session.SignIn(response.Value);
        Screens.Replace(Factory.CreateConnecting());
    }
}
