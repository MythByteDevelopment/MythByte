using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MythByte.MapEditor;
using MythByte.MapEditor.Ui;

namespace MythByte.UnitTests.MapEditor;

public class DependenciesTests
{
    [Fact]
    public void RegisterMapEditor_ValidOptions_ResolvesEditorScreen()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MapEditor:WindowWidth"] = "1600",
                ["MapEditor:WindowHeight"] = "900",
                ["MapEditor:ContentDirectory"] = Path.Combine(AppContext.BaseDirectory, "Content"),
                ["MapEditor:StampsDirectory"] = "Stamps",
                ["MapEditor:ApiBaseUrl"] = "https://api.test/",
                ["MapEditor:ApiTimeoutSeconds"] = "5",
                ["MapEditor:ReleasesUrl"] = "https://api.test/",
                ["MapEditor:Repository"] = "Owner/Repo",
                ["MapEditor:UndoSteps"] = "100"
            })
            .Build();
        using var provider = new ServiceCollection().RegisterMapEditor(configuration).BuildServiceProvider();

        var screen = provider.GetRequiredService<EditorScreen>();

        Assert.NotNull(screen);
    }
}
