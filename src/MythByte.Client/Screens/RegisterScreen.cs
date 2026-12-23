using MythByte.Client.Api;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Accounts;
using MythByte.Shared.Validation;

namespace MythByte.Client.Screens;

public class RegisterScreen : FormScreen
{
    private readonly IApiClient _api;
    private readonly TextField _username = new("Username", FieldLimits.UsernameMaxLength);
    private readonly TextField _email = new("Email", FieldLimits.EmailMaxLength);
    private readonly TextField _password = new("Password", FieldLimits.PasswordMaxLength, masked: true);
    private readonly TextField _repeat = new("Repeat password", FieldLimits.PasswordMaxLength, masked: true);

    public RegisterScreen(IScreenManager screens, IScreenFactory factory, IAuthSession session, IApiClient api, IButtonPrompts prompts) : base(screens, factory, session, prompts)
    {
        _api = api;
        Fields = [_username, _email, _password, _repeat];
    }

    public override string Title => "Create account";
    public override IReadOnlyList<TextField> Fields { get; }
    public override IReadOnlyList<string> Buttons { get; } = ["Create account", "Back to log in"];
    protected override string BusyText => "Creating account...";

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
            ?? (_password.Value == _repeat.Value ? null : "The passwords do not match.");

        if (problem is not null)
        {
            ShowProblem(problem);
            return;
        }

        Send(_api.RegisterAsync(new RegisterRequest { Username = username, Email = email, Password = _password.Value }));
    }

    protected override void OnBack() => Screens.Replace(Factory.CreateLogin());
}
