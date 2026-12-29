using Microsoft.Extensions.Options;
using Moq;
using MythByte.Client.Api;
using MythByte.Client.Connections;
using MythByte.Client.Localization;
using MythByte.Client.Maps;
using MythByte.Client.Options;
using MythByte.Client.Rendering;
using MythByte.Client.Screens;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Client.Updates;
using MythByte.Client.World;
using MythByte.UnitTests.Shared;

namespace MythByte.UnitTests.Client;

public static class ScreenSamples
{
    private static readonly IOptions<ClientOptions> Options = Microsoft.Extensions.Options.Options.Create(ConnectingScreenTests.Options());

    public static IScreen Create(string screen, IButtonPrompts prompts, ILocalizer texts)
    {
        var screens = Mock.Of<IScreenManager>();
        var factory = Mock.Of<IScreenFactory>();

        return screen switch
        {
            "title" => new TitleScreen(screens, factory, prompts, texts),
            "login" => new LoginScreen(screens, factory, Mock.Of<IAuthSession>(), Mock.Of<IApiClient>(), prompts, texts),
            "register" => new RegisterScreen(screens, factory, Mock.Of<IAuthSession>(), Mock.Of<IApiClient>(), prompts, texts),
            "world" => new WorldScreen(screens, factory, Mock.Of<IMapLoader>(m => m.Load(It.IsAny<string>()) == TestMaps.Create(5, 5, null, null, 2, 2)), Options, prompts),
            "pause" => new PauseMenuScreen(screens, factory, prompts, Mock.Of<IGameConnection>(), Mock.Of<IAuthSession>(s => s.IsLoggedIn), texts, Mock.Of<IWorldScene>()),
            "bug_report" => new BugReportScreen(screens, Mock.Of<IApiClient>(), Mock.Of<IScreenshots>(), prompts, texts, Mock.Of<IWorldScene>()),
            "connecting" => new ConnectingScreen(screens, factory, Mock.Of<IGameConnection>(), Options, texts),
            "update" => new UpdateScreen(screens, factory, Mock.Of<ILauncherStarter>(l => l.IsAvailable), prompts, texts, "Update your client."),
            _ => throw new ArgumentOutOfRangeException(nameof(screen), screen, null)
        };
    }
}
