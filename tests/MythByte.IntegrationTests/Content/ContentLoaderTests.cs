using MythByte.Infrastructure.ContentLoading;
using MythByte.Shared.Localization;

namespace MythByte.IntegrationTests.Content;

public class ContentLoaderTests : IDisposable
{
    private static readonly LanguageCatalog Texts = LanguageCatalog.Load();

    private readonly ContentDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Fact]
    public void Load_RepositoryContent_LoadsBasicSkills()
    {
        var content = ContentLoader.Load(ContentLoader.ResolveDirectory("Content"), Texts);

        Assert.Equal(["attack", "block", "heal", "slow"], content.Skills.Select(s => s.Key));
        Assert.All(content.Skills, s => Assert.True(s.IsBasic));
    }

    [Fact]
    public void Load_ValidFile_ReturnsItems()
    {
        _directory.WithSkills(ContentDirectory.Skill("attack"), ContentDirectory.Skill("bite"));

        var content = ContentLoader.Load(_directory.Path, Texts);

        Assert.Equal(["attack", "bite"], content.Skills.Select(s => s.Key));
    }

    [Fact]
    public void Load_CommentsAndTrailingCommas_ReturnsItems()
    {
        _directory.WithFile("skills.json", """
            {
              // basic skills
              "schemaVersion": 1,
              "items": [ { "key": "attack", "nameKey": "skill.attack.name", "descriptionKey": "skill.attack.description", "effect": "Damage", "power": 20, }, ],
            }
            """);

        var content = ContentLoader.Load(_directory.Path, Texts);

        Assert.Single(content.Skills);
    }

    [Fact]
    public void Load_MissingFile_ThrowsWithFileName()
    {
        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        Assert.Equal(["skills.json: file is missing."], exception.Errors);
    }

    [Fact]
    public void Load_InvalidJson_ThrowsWithLine()
    {
        _directory.WithFile("skills.json", "{ \"schemaVersion\": 1,\n \"items\": [ { \"key\": } ] }");

        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        var error = Assert.Single(exception.Errors);
        Assert.StartsWith("skills.json: ", error);
        Assert.Contains("LineNumber: 1", error);
    }

    [Fact]
    public void Load_UnknownProperty_ThrowsWithPropertyName()
    {
        _directory.WithFile("skills.json", """{ "schemaVersion": 1, "items": [ { "key": "attack", "nmae": "Attack" } ] }""");

        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        Assert.Contains("nmae", Assert.Single(exception.Errors));
    }

    [Fact]
    public void Load_MissingSchemaVersion_Throws()
    {
        _directory.WithFile("skills.json", """{ "items": [] }""");

        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        Assert.Equal(["skills.json: schemaVersion is required, expected 1."], exception.Errors);
    }

    [Fact]
    public void Load_UnsupportedSchemaVersion_Throws()
    {
        _directory.WithFile("skills.json", """{ "schemaVersion": 2, "items": [] }""");

        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        Assert.Equal(["skills.json: schemaVersion 2 is not supported, expected 1."], exception.Errors);
    }

    [Fact]
    public void Load_MissingItems_Throws()
    {
        _directory.WithFile("skills.json", """{ "schemaVersion": 1 }""");

        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        Assert.Equal(["skills.json: items is required."], exception.Errors);
    }

    [Fact]
    public void Load_DuplicateKey_ThrowsWithBothPositions()
    {
        _directory.WithSkills(ContentDirectory.Skill("attack"), ContentDirectory.Skill("attack"));

        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        Assert.Equal(["skills.json items[1] (attack): key 'attack' is already used by items[0]."], exception.Errors);
    }

    [Fact]
    public void Load_TextKeyNotInEnglish_ThrowsWithKey()
    {
        _directory.WithFile("skills.json", """{ "schemaVersion": 1, "items": [ { "key": "bite", "nameKey": "skill.bite.name", "descriptionKey": "skill.attack.description", "effect": "Damage", "power": 20 } ] }""");

        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        Assert.Equal(["skills.json items[0] (bite): nameKey 'skill.bite.name' does not exist in the English language files."], exception.Errors);
    }

    [Fact]
    public void Load_NullItem_Throws()
    {
        _directory.WithFile("skills.json", """{ "schemaVersion": 1, "items": [ null ] }""");

        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        Assert.Equal(["skills.json items[0]: item is empty."], exception.Errors);
    }

    [Fact]
    public void Load_SeveralProblems_ReportsAllInOneException()
    {
        _directory.WithSkills(ContentDirectory.Skill("Attack"), ContentDirectory.Skill("heal", "Heal", 150));

        var exception = Assert.Throws<ContentValidationException>(() => ContentLoader.Load(_directory.Path, Texts));

        Assert.Equal(2, exception.Errors.Count);
        Assert.Contains("skills.json items[0] (Attack)", exception.Message);
        Assert.Contains("skills.json items[1] (heal): power 150 must be between 1 and 100 for effect Heal.", exception.Message);
    }

    [Fact]
    public void Load_RelativeDirectoryFromOptions_ResolvesFromAppFolder()
    {
        var loader = new ContentLoader(Microsoft.Extensions.Options.Options.Create(new MythByte.Infrastructure.Options.ContentOptions { Directory = "Content" }), Texts);

        var content = loader.Load();

        Assert.Equal(4, content.Skills.Count);
    }
}
