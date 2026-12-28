using MythByte.Client.Localization;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Accounts;

namespace MythByte.Client.Screens;

public abstract class AuthFormScreen(IScreenManager screens, IScreenFactory factory, IAuthSession session, IButtonPrompts prompts, ILocalizer texts) : FormScreen<AuthResponse>(prompts, texts)
{
    protected IScreenManager Screens { get; } = screens;
    protected IScreenFactory Factory { get; } = factory;

    protected override void OnSucceeded(AuthResponse response)
    {
        session.SignIn(response);
        Screens.Replace(Factory.CreateConnecting());
    }
}
