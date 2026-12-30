using Microsoft.Extensions.Logging;
using Moq;
using MythByte.Client.Localization;
using MythByte.Shared.Localization;
using MythByte.UnitTests.Shared;

namespace MythByte.UnitTests.Client;

public class LocalizerTests
{
    private static readonly LanguageCatalog Catalog = new(new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
        ["en"] = new Dictionary<string, string> { ["test.yes"] = "Yes", ["test.no"] = "No", ["test.length"] = "{min} to {max}" },
        ["nl"] = new Dictionary<string, string> { ["test.yes"] = "Ja" }
    });

    private readonly Mock<ILogger<Localizer>> _logger = new();

    private Localizer Create(string language) => new(Catalog, language, _logger.Object);

    private void VerifyWarnings(int count) => _logger.Verify(
        l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
        Times.Exactly(count));

    [Fact]
    public void Get_TextInLanguage_ReturnsThatText()
    {
        var result = Create("nl").Get("test.yes");

        Assert.Equal("Ja", result);
        VerifyWarnings(0);
    }

    [Fact]
    public void Get_TextMissingInLanguage_ReturnsEnglishAndLogsOnce()
    {
        var sut = Create("nl");

        var first = sut.Get("test.no");
        var second = sut.Get("test.no");

        Assert.Equal("No", first);
        Assert.Equal("No", second);
        VerifyWarnings(1);
    }

    [Fact]
    public void Get_TextMissingEverywhere_ReturnsKeyAndLogs()
    {
        var result = Create("en").Get("test.unknown");

        Assert.Equal("test.unknown", result);
        VerifyWarnings(1);
    }

    [Fact]
    public void Get_TextMissingEverywhereWithFallback_ReturnsFallback()
    {
        var result = Create("en").Get(new TextMessage("test.unknown"), "From the API");

        Assert.Equal("From the API", result);
    }

    [Fact]
    public void Get_Arguments_FillsPlaceholders()
    {
        var result = Create("nl").Get("test.length", ("min", 3), ("max", 32));

        Assert.Equal("3 to 32", result);
    }

    [Fact]
    public void Constructor_LanguageWithoutFiles_UsesEnglishAndLogs()
    {
        var sut = Create("fr");

        Assert.Equal("en", sut.Language);
        Assert.Equal("Yes", sut.Get("test.yes"));
        VerifyWarnings(1);
    }

    [Fact]
    public void Constructor_LanguageInOtherCase_UsesThatLanguage()
    {
        using var directory = new LanguageDirectory().WithFile("en/ui.json", ("test.yes", "Yes")).WithFile("nl/ui.json", ("test.yes", "Ja"));
        var sut = new Localizer(LanguageCatalog.Load(directory.Path), "NL", _logger.Object);

        var result = sut.Get("test.yes");

        Assert.Equal("Ja", result);
    }

    [Fact]
    public void Get_TextWithMarkers_ReturnsBoldAndIcon()
    {
        using var directory = new LanguageDirectory().WithFile("en/ui.json", ("test.price", "Pay [b]{price}[/b] [coin]"));
        var sut = new Localizer(LanguageCatalog.Load(directory.Path), "en", _logger.Object);

        var result = sut.Get("test.price", ("price", 5));

        Assert.Equal("Pay \uE0005\uE001 \uE010", result);
    }

    [Fact]
    public void Get_PlayerTextWithMarkers_KeepsItAsPlainText()
    {
        using var directory = new LanguageDirectory().WithFile("en/ui.json", ("test.hello", "Hello {name}"));
        var sut = new Localizer(LanguageCatalog.Load(directory.Path), "en", _logger.Object);

        var result = sut.Get("test.hello", ("name", "[coin]\uE000\uE010Mira"));

        Assert.Equal("Hello [coin]Mira", result);
    }
}
