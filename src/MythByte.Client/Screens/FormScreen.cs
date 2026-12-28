using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;
using MythByte.Client.Ui;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;

namespace MythByte.Client.Screens;

public abstract class FormScreen<TResponse>(IButtonPrompts prompts, ILocalizer texts) : IScreen
{
    private const int FirstFieldY = 270;
    private const int FieldSpacing = 120;
    private const int ButtonScale = 6;
    private const int ButtonSpacing = 72;

    private static readonly ButtonPrompt[] Prompts =
    [
        new(UiTexts.KeyTab, GameAction.Down, UiTexts.PromptNext),
        new(UiTexts.KeyEnter, GameAction.Confirm, UiTexts.PromptChoose),
        new(UiTexts.KeyEscape, GameAction.Back, UiTexts.PromptBack)
    ];

    private Task<ApiResponse<TResponse>>? _pending;
    private TextMessage? _message;
    private string? _untranslatedMessage;
    private float _time;

    protected ILocalizer Texts { get; } = texts;

    public bool IsOverlay => false;
    public int FocusIndex { get; protected set; }
    public string? Message => _message is null ? _untranslatedMessage : Texts.Get(_message, _untranslatedMessage);
    public bool IsBusy => _pending is not null;

    public OnScreenKeyboard Keyboard { get; } = new(texts);

    public abstract string TitleText { get; }
    public abstract IReadOnlyList<TextField> Fields { get; }
    public abstract IReadOnlyList<string> ButtonTexts { get; }

    protected abstract string BusyText { get; }
    protected virtual string? HintText => null;
    protected virtual int FormWidth => 1100;
    protected virtual Color HintColor => Palette.Stone;
    protected abstract void OnButton(int index);
    protected abstract void OnBack();
    protected abstract void OnSucceeded(TResponse response);
    protected virtual void OnLastField() => OnButton(0);
    protected virtual void OnSideways(int buttonIndex, int delta) { }
    protected virtual string ButtonLabel(int index) => Texts.Get(ButtonTexts[index]);

    private int ItemCount => Fields.Count + ButtonTexts.Count;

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
        else if (input.IsKeyPressed(Keys.Left) || input.IsGamePadPressed(GameAction.Left))
            MoveSideways(-1);
        else if (input.IsKeyPressed(Keys.Right) || input.IsGamePadPressed(GameAction.Right))
            MoveSideways(1);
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
        canvas.TextCentered(Texts.Get(TitleText), 90, 12, Palette.Parchment);

        var left = (canvas.Width - FormWidth) / 2;
        var caretVisible = (int)(_time * 2) % 2 == 0;

        var buttonsY = FirstFieldY;
        for (var index = 0; index < Fields.Count; index++)
        {
            var area = new Rectangle(left, buttonsY, FormWidth, Fields[index].AreaHeight);
            Fields[index].Draw(canvas, Texts, area, index == FocusIndex, caretVisible && !IsBusy);
            buttonsY += FieldSpacing + area.Height - TextField.Height;
        }

        for (var index = 0; index < ButtonTexts.Count; index++)
        {
            var focused = Fields.Count + index == FocusIndex;
            var color = focused ? Palette.Parchment : Palette.Stone;
            var y = buttonsY + index * ButtonSpacing;
            if (focused)
                canvas.Text(">", new Vector2(left, y), ButtonScale, color);
            canvas.Text(ButtonLabel(index), new Vector2(left + 72, y), ButtonScale, color);
        }

        var status = IsBusy ? Texts.Get(BusyText) : Message;
        var statusY = buttonsY + ButtonTexts.Count * ButtonSpacing + 24;
        if (!string.IsNullOrEmpty(status))
            canvas.TextCentered(status, statusY, 4, IsBusy ? Palette.Stone : Palette.FadedRed);
        else if (HintText is not null)
            canvas.TextCentered(Texts.Get(HintText), statusY, 4, HintColor);

        if (Keyboard.IsOpen)
            Keyboard.Draw(canvas, prompts, caretVisible);
        else
            prompts.DrawCentered(canvas, Prompts, canvas.Height - ButtonPrompts.IconSize * 4 - 32, 4);
    }

    protected void Send(Task<ApiResponse<TResponse>> call)
    {
        ShowMessage(null);
        _pending = call;
    }

    protected void ShowProblem(TextMessage problem) => ShowMessage(problem);

    private void ShowMessage(TextMessage? message, string? untranslated = null)
    {
        _message = message;
        _untranslatedMessage = untranslated;
    }

    private void Move(int delta) => FocusIndex = (FocusIndex + delta + ItemCount) % ItemCount;

    private void Choose()
    {
        if (FocusIndex < Fields.Count - 1)
        {
            FocusIndex++;
            return;
        }

        if (FocusIndex < Fields.Count)
            OnLastField();
        else
            OnButton(FocusIndex - Fields.Count);
    }

    private void MoveSideways(int delta)
    {
        if (FocusIndex >= Fields.Count)
            OnSideways(FocusIndex - Fields.Count, delta);
    }

    private void ChooseWithGamePad()
    {
        if (FocusIndex < Fields.Count)
            Keyboard.Open(Fields[FocusIndex]);
        else
            OnButton(FocusIndex - Fields.Count);
    }

    private void Complete(Task<ApiResponse<TResponse>> call)
    {
        _pending = null;

        var response = call.IsCompletedSuccessfully
            ? call.Result
            : ApiResponse<TResponse>.Fail(ApiMessages.ServerUnreachable);

        if (!response.Succeeded || response.Value is null)
        {
            ShowFailure(response);
            return;
        }

        OnSucceeded(response.Value);
    }

    private void ShowFailure(ApiResponse<TResponse> response)
    {
        if (response.MessageKey is not null)
            ShowMessage(new TextMessage(response.MessageKey, response.MessageArguments), response.Message);
        else if (response.Message is not null)
            ShowMessage(null, response.Message);
        else
            ShowMessage(ApiMessages.UnexpectedError);
    }
}
