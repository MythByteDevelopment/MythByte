using MythByte.Shared.Localization;

namespace MythByte.UnitTests.Shared;

public class LanguageCatalogTests : IDisposable
{
    private readonly LanguageDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private IReadOnlyList<string> LoadErrors() =>
        Assert.Throws<LanguageFileException>(() => LanguageCatalog.Load(_directory.Path)).Errors;

    [Fact]
    public void Load_NewLanguageFolder_AddsLanguageWithTextsOfAllItsFiles()
    {
        _directory
            .WithFile("en/ui.json", ("test.yes", "Yes"))
            .WithFile("nl/ui.json", ("test.yes", "Ja"))
            .WithFile("nl/skills.json", ("skill.bite.name", "Beet"));

        var catalog = LanguageCatalog.Load(_directory.Path);

        Assert.Equal(["en", "nl"], catalog.Languages.Order());
        Assert.Equal("Ja", catalog.Find("nl", "test.yes"));
        Assert.Equal("Beet", catalog.Find("nl", "skill.bite.name"));
        Assert.Null(catalog.Find("en", "skill.bite.name"));
    }

    [Fact]
    public void Load_NoEnglishFolder_Throws()
    {
        _directory.WithFile("nl/ui.json", ("test.yes", "Ja"));

        var errors = LoadErrors();

        Assert.Equal(["en: folder is missing."], errors);
    }

    [Fact]
    public void Load_MissingDirectory_Throws()
    {
        var exception = Assert.Throws<LanguageFileException>(() => LanguageCatalog.Load(Path.Combine(_directory.Path, "missing")));

        Assert.Equal(["en: folder is missing."], exception.Errors);
    }

    [Fact]
    public void Load_InvalidKeyAndEmptyText_ReportsBoth()
    {
        _directory.WithFile("en/ui.json", ("Yes", "Yes"), ("test.empty", " "));

        var errors = LoadErrors();

        Assert.Equal(["en/ui.json: key 'Yes' must be lower case words with a dot between them, for example login.title.", "en/ui.json: text of 'test.empty' is empty."], errors);
    }

    [Fact]
    public void Load_KeyInTwoFiles_ReportsBothFiles()
    {
        _directory.WithFile("en/a.json", ("test.yes", "Yes")).WithFile("en/b.json", ("test.yes", "Yep"));

        var errors = LoadErrors();

        Assert.Equal(["en/b.json: key 'test.yes' is already used in en/a.json."], errors);
    }

    [Fact]
    public void Load_KeyTwiceInOneFile_Throws()
    {
        _directory.WithJson("en/ui.json", """{ "schemaVersion": 1, "texts": { "test.yes": "Yes", "test.yes": "Yep" } }""");

        var errors = LoadErrors();

        Assert.StartsWith("en/ui.json: ", Assert.Single(errors));
    }

    [Fact]
    public void Load_InvalidJson_ThrowsWithFileName()
    {
        _directory.WithJson("en/ui.json", "{ not json");

        var errors = LoadErrors();

        Assert.StartsWith("en/ui.json: ", Assert.Single(errors));
    }

    [Fact]
    public void Load_MissingSchemaVersionAndTexts_ReportsBoth()
    {
        _directory.WithJson("en/ui.json", "{ }");

        var errors = LoadErrors();

        Assert.Equal(["en/ui.json: schemaVersion must be 1.", "en/ui.json: texts is required."], errors);
    }

    [Fact]
    public void InEnglish_MessageWithArguments_FillsPlaceholders()
    {
        _directory.WithFile("en/ui.json", ("test.length", "{min} to {max} {other}"));

        var result = LanguageCatalog.Load(_directory.Path).InEnglish(TextMessage.With("test.length", ("min", 3), ("max", 32)));

        Assert.Equal("3 to 32 {other}", result);
    }

    [Fact]
    public void InEnglish_UnknownKey_ReturnsKey()
    {
        _directory.WithFile("en/ui.json", ("test.yes", "Yes"));

        var result = LanguageCatalog.Load(_directory.Path).InEnglish(new TextMessage("test.unknown"));

        Assert.Equal("test.unknown", result);
    }
}
