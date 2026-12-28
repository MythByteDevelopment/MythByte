using MythByte.Client.Api;
using MythByte.Client.Localization;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Accounts;
using MythByte.Shared.Validation;

namespace MythByte.Client.Screens;

public class LoginScreen : AuthFormScreen
{
    private readonly IApiClient _api;
    private readonly TextField _login = new(UiTexts.LoginName, FieldLimits.EmailMaxLength);
    private readonly TextField _password = new(UiTexts.LoginPassword, FieldLimits.PasswordMaxLength, masked: true);

    public LoginScreen(IScreenManager screens, IScreenFactory factory, IAuthSession session, IApiClient api, IButtonPrompts prompts, ILocalizer texts) : base(screens, factory, session, prompts, texts)
    {
        _api = api;
        Fields = [_login, _password];
    }

    public override string TitleText => UiTexts.LoginTitle;
    public override IReadOnlyList<TextField> Fields { get; }
    public override IReadOnlyList<string> ButtonTexts { get; } = [UiTexts.LoginSubmit, UiTexts.LoginCreateAccount];
    protected override string BusyText => UiTexts.LoginBusy;

    protected override void OnButton(int index)
    {
        if (index == 1)
        {
            Screens.Replace(Factory.CreateRegister());
            return;
        }

        if (string.IsNullOrWhiteSpace(_login.Value))
        {
            ShowProblem(AccountMessages.LoginRequired);
            return;
        }

        if (string.IsNullOrEmpty(_password.Value))
        {
            ShowProblem(AccountMessages.PasswordRequired);
            return;
        }

        Send(_api.LoginAsync(new LoginRequest { Login = _login.Value.Trim(), Password = _password.Value }));
    }

    protected override void OnBack() => Screens.Replace(Factory.CreateTitle());
}
