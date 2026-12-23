using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Launcher;
using MythByte.Launcher.Ui;
using MythByte.Launcher.Updates;

namespace MythByte.UnitTests.Launcher;

public class DependenciesTests
{
    [Fact]
    public void RegisterLauncher_LauncherJson_ResolvesLauncherScreen()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "launcher.json"))
            .Build();
        using var provider = new ServiceCollection().RegisterLauncher(configuration, new LaunchArguments((int?)null)).BuildServiceProvider();

        var screen = provider.GetRequiredService<LauncherScreen>();

        Assert.NotNull(screen);
    }
}
