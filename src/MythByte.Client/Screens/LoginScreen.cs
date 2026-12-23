using MythByte.Client.Api;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Accounts;
using MythByte.Shared.Validation;

namespace MythByte.Client.Screens;

public class LoginScreen : FormScreen
{
    private readonly IApiClient _api;
    private readonly TextField _login = new("Username or email", FieldLimits.EmailMaxLength);
    private readonly TextField _password = new("Password", FieldLimits.PasswordMaxLength, masked: true);

    public LoginScreen(IScreenManager screens, IScreenFactory factory, IAuthSession session, IApiClient api, IButtonPrompts prompts) : base(screens, factory, session, prompts)
    {
        _api = api;
        Fields = [_login, _password];
    }

    public override string Title => "Log in";
    public override IReadOnlyList<TextField> Fields { get; }
    public override IReadOnlyList<string> Buttons { get; } = ["Log in", "Create account"];
    protected override string BusyText => "Logging in...";

    protected override void OnButton(int index)
    {
        if (index == 1)
        {
            Screens.Replace(Factory.CreateRegister());
            return;
        }

        if (string.IsNullOrWhiteSpace(_login.Value))
        {
            ShowProblem("Username or email is required.");
            return;
        }

        if (string.IsNullOrEmpty(_password.Value))
        {
            ShowProblem("Password is required.");
            return;
        }

        Send(_api.LoginAsync(new LoginRequest { Login = _login.Value.Trim(), Password = _password.Value }));
    }

    protected override void OnBack() => Screens.Replace(Factory.CreateTitle());
}
