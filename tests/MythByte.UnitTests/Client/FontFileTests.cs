using Microsoft.Extensions.Logging.Abstractions;
using MythByte.Client.Rendering.Fonts;

namespace MythByte.UnitTests.Client;

public sealed class FontFileTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("mythbyte-fonts").FullName;

    public FontFileTests()
    {
        foreach (var path in Directory.GetFiles(GameFonts.DefaultDirectory))
            File.Copy(path, Path.Combine(_directory, Path.GetFileName(path)));
    }

    public void Dispose() => Directory.Delete(_directory, true);

    private FontFileException Load() =>
        Assert.Throws<FontFileException>(() => new GameFonts(_directory, NullLogger<GameFonts>.Instance));

    private void WriteBold(string glyph, string image = "bold.png") =>
        File.WriteAllText(Path.Combine(_directory, "bold.json"), $$"""{ "schemaVersion": 1, "image": "{{image}}", "capHeight": 7, "spacing": 1, "glyphs": [{{glyph}}] }""");

    [Theory]
    [InlineData("bold.json", "bold.json: file is missing.")]
    [InlineData("regular.png", "regular.json: image 'regular.png' is missing.")]
    public void Constructor_MissingFile_NamesTheFile(string file, string expected)
    {
        File.Delete(Path.Combine(_directory, file));

        var exception = Load();

        Assert.Equal([expected], exception.Errors);
        Assert.Contains(expected, exception.Message);
    }

    [Fact]
    public void Constructor_InvalidJson_NamesTheFile()
    {
        File.WriteAllText(Path.Combine(_directory, "icons.json"), "{ nope");

        var exception = Load();

        Assert.StartsWith("icons.json: ", Assert.Single(exception.Errors));
    }

    [Fact]
    public void Constructor_ImageIsNotPng_NamesTheImage()
    {
        File.WriteAllText(Path.Combine(_directory, "bold.png"), "text");

        var exception = Load();

        Assert.Equal(["bold.json: image 'bold.png' is not a PNG file."], exception.Errors);
    }

    [Theory]
    [InlineData("""{ "character": "A", "x": 5000, "y": 1, "width": 5, "height": 12, "baseline": 10 }""", "lies outside the image")]
    [InlineData("""{ "character": "A", "x": 1, "y": 1, "width": 0, "height": 12, "baseline": 10 }""", "width and height")]
    [InlineData("""{ "character": "A", "x": 1, "y": 1, "width": 5, "height": 12, "baseline": 10, "advance": 0 }""", "advance must be")]
    [InlineData("""{ "character": "A", "x": 1, "y": 1, "width": 5, "height": 12, "baseline": 13 }""", "baseline must be")]
    [InlineData("""{ "character": "AB", "x": 1, "y": 1, "width": 5, "height": 12, "baseline": 10 }""", "needs one character")]
    [InlineData("""{ "character": "", "x": 1, "y": 1, "width": 5, "height": 12, "baseline": 10 }""", "needs one character")]
    [InlineData("""{ "icon": "sword", "x": 1, "y": 1, "width": 5, "height": 12, "baseline": 10 }""", "needs one character")]
    [InlineData("", "glyphs is required")]
    public void Constructor_InvalidGlyph_ExplainsTheProblem(string glyph, string expected)
    {
        WriteBold(glyph);

        var exception = Load();

        Assert.Contains(expected, Assert.Single(exception.Errors));
    }

    [Fact]
    public void Constructor_SameCharacterTwice_ExplainsTheProblem()
    {
        const string glyph = """{ "character": "A", "x": 1, "y": 1, "width": 5, "height": 12, "baseline": 10 }""";
        WriteBold($"{glyph}, {glyph}");

        var exception = Load();

        Assert.Equal(["bold.json glyphs[1] (A): is used twice."], exception.Errors);
    }
}
