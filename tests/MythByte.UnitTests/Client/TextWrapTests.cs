using MythByte.Client.Rendering;
using MythByte.Client.Rendering.Fonts;

namespace MythByte.UnitTests.Client;

public class TextWrapTests
{
    private static int Length(string text) => TextMarkers.Remove(text).Length;

    [Fact]
    public void Lines_BoldAcrossLines_StaysBoldOnTheNextLine()
    {
        var lines = TextWrap.Lines(TextMarkers.Parse("a [b]bold word[/b] here"), 6, Length);

        Assert.Equal([$"a {TextMarkers.BoldStart}bold", $"{TextMarkers.BoldStart}word{TextMarkers.BoldEnd}", "here"], lines);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("abcde", "abcde")]
    [InlineData("abcdefg", "cdefg")]
    public void EndThatFits_Text_KeepsTheEnd(string text, string expected)
    {
        var result = TextWrap.EndThatFits(text, 5, Length);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Lines_LongText_BreaksBetweenWords()
    {
        var lines = TextWrap.Lines("Update your client to v1.2.3.", 14, Length);

        Assert.Equal(["Update your", "client to", "v1.2.3."], lines);
    }

    [Fact]
    public void Lines_WordLongerThanLine_KeepsWordWhole()
    {
        var lines = TextWrap.Lines("a verylongword b", 5, Length);

        Assert.Equal(["a", "verylongword", "b"], lines);
    }

    [Fact]
    public void Lines_EmptyText_ReturnsNothing()
    {
        Assert.Empty(TextWrap.Lines(string.Empty, 10, Length));
    }

    [Theory]
    [InlineData("", new[] { "" })]
    [InlineData("abc", new[] { "abc" })]
    [InlineData("abc def ", new[] { "abc ", "def " })]
    [InlineData("a verylongword", new[] { "a ", "veryl", "ongwo", "rd" })]
    public void TypedLines_Text_KeepsEveryCharacter(string text, string[] expected)
    {
        var lines = TextWrap.TypedLines(text, 5, Length);

        Assert.Equal(expected, lines);
        Assert.Equal(text, string.Concat(lines));
    }
}
