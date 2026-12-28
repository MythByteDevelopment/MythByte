using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MythByte.GameServer;
using MythByte.Rules.Options;
using MythByte.UnitTests.Rules;

namespace MythByte.UnitTests.GameServer;

public class GameRulesOptionsTests
{
    [Fact]
    public void GameRules_FromAppSettings_MatchTheDocumentedValues()
    {
        var options = Load([]);

        Assert.Equivalent(BattleTestData.Options(), options, strict: true);
    }

    [Theory]
    [InlineData("CatchMinChance", "0.96")]
    [InlineData("RunMinChance", "0.96")]
    [InlineData("CatchFullHpFactor", "1.1")]
    [InlineData("RunBaseChance", "-0.1")]
    public void GameRules_InvalidValue_IsRefused(string key, string value)
    {
        var settings = new Dictionary<string, string?> { [$"{GameRulesOptions.SectionName}:{key}"] = value };

        Assert.Throws<OptionsValidationException>(() => Load(settings));
    }

    private static GameRulesOptions Load(Dictionary<string, string?> overrides)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(SettingsFile())
            .AddInMemoryCollection(overrides)
            .Build();
        var services = new ServiceCollection().RegisterGameServer(configuration).BuildServiceProvider();

        return services.GetRequiredService<IOptions<GameRulesOptions>>().Value;
    }

    private static string SettingsFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "MythByte.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory!.FullName, "src", "MythByte.GameServer", "appsettings.json");
    }
}
