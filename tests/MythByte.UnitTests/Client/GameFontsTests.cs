using Microsoft.Extensions.Logging;
using Moq;
using MythByte.Client.Rendering.Fonts;

namespace MythByte.UnitTests.Client;

public class GameFontsTests
{
    private const string Accents = "\u00c0\u00c1\u00c2\u00c3\u00c4\u00c5\u00c6\u00c7\u00c8\u00c9\u00ca\u00cb\u00cc\u00cd\u00ce\u00cf\u00d0\u00d1\u00d2\u00d3\u00d4\u00d5\u00d6\u00d8\u00d9\u00da\u00db\u00dc\u00dd\u00de\u0178\u0152\u1e9e\u00df\u00e0\u00e1\u00e2\u00e3\u00e4\u00e5\u00e6\u00e7\u00e8\u00e9\u00ea\u00eb\u00ec\u00ed\u00ee\u00ef\u00f0\u00f1\u00f2\u00f3\u00f4\u00f5\u00f6\u00f8\u00f9\u00fa\u00fb\u00fc\u00fd\u00fe\u00ff\u0153";
    private const string Typography = "\u00a7\u00b0\u20ac\u2018\u2019\u201c\u201d\u2013\u2014\u2026";

    private readonly Mock<ILogger<GameFonts>> _logger = new();
    private readonly GameFonts _sut;

    public GameFontsTests()
    {
        _sut = new GameFonts(GameFonts.DefaultDirectory, _logger.Object);
    }

    private static string Keyboard => string.Concat(Enumerable.Range(' ', '~' - ' ' + 1).Select(code => (char)code));

    private void VerifyWarnings(int count) =>
        _logger.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Exactly(count));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Place_ReadableFont_HasEveryCharacter(bool bold)
    {
        var text = Keyboard + Accents + Typography;

        var placed = _sut.Place(bold ? TextMarkers.BoldStart + text : text);

        Assert.Equal(text.Length, placed.Count);
        Assert.All(placed, glyph => Assert.NotNull(glyph.Glyph));
        VerifyWarnings(0);
    }

    [Fact]
    public void Place_Title_UsesTheBoldFont()
    {
        var title = _sut.Place("MythByte", title: true);

        Assert.Equal(_sut.Place(TextMarkers.BoldStart + "MythByte"), title);
    }

    [Fact]
    public void Place_EveryIcon_ComesFromTheIconSheet()
    {
        var text = TextMarkers.Parse(string.Concat(TextMarkers.Icons.Select(name => $"[{name}]")));

        var placed = _sut.Place(text);

        Assert.Equal(TextMarkers.Icons.Count(), placed.Count);
        Assert.All(placed, glyph => Assert.NotNull(glyph.Glyph));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("A", 25)]
    [InlineData("AB", 41)]
    [InlineData("Il", 18)]
    [InlineData("iii", 24)]
    public void Measure_Text_AddsAdvanceOfEveryLetter(string text, int expected)
    {
        var result = _sut.Measure(text);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Measure_BoldWord_UsesBoldWidthOnlyForThatWord()
    {
        var result = _sut.Measure(TextMarkers.Parse("A[b]A[/b]A"));

        Assert.Equal(25 + 26 + 25, result);
    }

    [Fact]
    public void Place_LettersBelowTheBaseline_ReachLower()
    {
        var glyph = Assert.Single(_sut.Place("g")).Glyph!;

        Assert.True(glyph.Source.Height > glyph.Baseline);
    }

    [Theory]
    [InlineData("\u4e16")]
    [InlineData("\ud83d\ude00")]
    public void Place_UnknownCharacter_IsOneBoxAndLoggedOnce(string character)
    {
        _sut.Place(character);

        var placed = Assert.Single(_sut.Place(character));

        Assert.Null(placed.Glyph);
        Assert.Equal(16, placed.Width);
        VerifyWarnings(1);
    }

    [Fact]
    public void Place_HalfACharacter_IsOneBox()
    {
        var placed = Assert.Single(_sut.Place('\ud83d'.ToString()));

        Assert.Null(placed.Glyph);
    }
}
