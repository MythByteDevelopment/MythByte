using Microsoft.Extensions.DependencyInjection;

namespace MythByte.Client.Screens;

public class ScreenFactory(IServiceProvider serviceProvider) : IScreenFactory
{
    public IScreen CreateTitle() => ActivatorUtilities.CreateInstance<TitleScreen>(serviceProvider);

    public IScreen CreateLogin() => ActivatorUtilities.CreateInstance<LoginScreen>(serviceProvider);

    public IScreen CreateRegister() => ActivatorUtilities.CreateInstance<RegisterScreen>(serviceProvider);

    public IScreen CreateConnecting() => ActivatorUtilities.CreateInstance<ConnectingScreen>(serviceProvider);

    public IScreen CreateUpdate(string reason) => ActivatorUtilities.CreateInstance<UpdateScreen>(serviceProvider, reason);

    public IScreen CreateWorld() => ActivatorUtilities.CreateInstance<WorldScreen>(serviceProvider);

    public IScreen CreatePauseMenu() => ActivatorUtilities.CreateInstance<PauseMenuScreen>(serviceProvider);
}
