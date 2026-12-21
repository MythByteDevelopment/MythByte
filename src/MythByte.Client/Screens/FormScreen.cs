using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.Client.Rendering;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;

namespace MythByte.Client.Screens;

public abstract class FormScreen(IScreenManager screens, IScreenFactory factory, IAuthSession session) : IScreen
{
    private const int FirstFieldY = 270;
    private const int FieldSpacing = 120;
    private const int ButtonScale = 6;
    private const int ButtonSpacing = 72;
    private const int FormWidth = 1100;

    private Task<ApiResponse<AuthResponse>>? _pending;
    private float _time;

    protected IScreenManager Screens { get; } = screens;
    protected IScreenFactory Factory { get; } = factory;

    public bool IsOverlay => false;
    public int FocusIndex { get; protected set; }
    public string? Message { get; protected set; }
    public bool IsBusy => _pending is not null;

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

        if (input.IsKeyPressed(Keys.Escape))
        {
            OnBack();
            return;
        }

        if (input.IsKeyPressed(Keys.Tab))
            Move(input.IsKeyDown(Keys.LeftShift) || input.IsKeyDown(Keys.RightShift) ? -1 : 1);
        else if (input.IsKeyPressed(Keys.Down))
            Move(1);
        else if (input.IsKeyPressed(Keys.Up))
            Move(-1);
        else if (input.IsKeyPressed(Keys.Enter))
            Choose();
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
            Fields[index].Draw(canvas, area, index == FocusIndex && !IsBusy, caretVisible);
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

        canvas.TextCentered("Tab - next   Enter - choose   Esc - back", canvas.Height - PixelFont.MeasureHeight(4) - 32, 4, Palette.Stone);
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
        Screens.Replace(Factory.CreateWorld());
    }
}
