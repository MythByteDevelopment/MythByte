using MythByte.Client.Api;
using MythByte.Client.Localization;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Accounts;
using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Client.Screens;

public class RegisterScreen : AuthFormScreen
{
    private readonly IApiClient _api;
    private readonly TextField _username = new(UiTexts.RegisterUsername, FieldLimits.UsernameMaxLength);
    private readonly TextField _email = new(UiTexts.RegisterEmail, FieldLimits.EmailMaxLength);
    private readonly TextField _password = new(UiTexts.RegisterPassword, FieldLimits.PasswordMaxLength, masked: true);
    private readonly TextField _repeat = new(UiTexts.RegisterRepeatPassword, FieldLimits.PasswordMaxLength, masked: true);

    public RegisterScreen(IScreenManager screens, IScreenFactory factory, IAuthSession session, IApiClient api, IButtonPrompts prompts, ILocalizer texts) : base(screens, factory, session, prompts, texts)
    {
        _api = api;
        Fields = [_username, _email, _password, _repeat];
    }

    public override string TitleText => UiTexts.RegisterTitle;
    public override IReadOnlyList<TextField> Fields { get; }
    public override IReadOnlyList<string> ButtonTexts { get; } = [UiTexts.RegisterSubmit, UiTexts.RegisterBackToLogin];
    protected override string BusyText => UiTexts.RegisterBusy;

    protected override void OnButton(int index)
    {
        if (index == 1)
        {
            OnBack();
            return;
        }

        var username = _username.Value.Trim();
        var email = _email.Value.Trim();
        var problem = AccountRules.UsernameProblem(username)
            ?? AccountRules.EmailProblem(email)
            ?? AccountRules.PasswordProblem(_password.Value)
            ?? (_password.Value == _repeat.Value ? null : new TextMessage(UiTexts.RegisterPasswordsDiffer));

        if (problem is not null)
        {
            ShowProblem(problem);
            return;
        }

        Send(_api.RegisterAsync(new RegisterRequest { Username = username, Email = email, Password = _password.Value }));
    }

    protected override void OnBack() => Screens.Replace(Factory.CreateLogin());
}
