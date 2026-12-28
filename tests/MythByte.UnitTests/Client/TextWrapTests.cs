using MythByte.Client.Rendering;

namespace MythByte.UnitTests.Client;

public class TextWrapTests
{
    [Fact]
    public void Lines_LongText_BreaksBetweenWords()
    {
        var lines = TextWrap.Lines("Update your client to v1.2.3.", 14);

        Assert.Equal(["Update your", "client to", "v1.2.3."], lines);
    }

    [Fact]
    public void Lines_WordLongerThanLine_KeepsWordWhole()
    {
        var lines = TextWrap.Lines("a verylongword b", 5);

        Assert.Equal(["a", "verylongword", "b"], lines);
    }

    [Fact]
    public void Lines_EmptyText_ReturnsNothing()
    {
        Assert.Empty(TextWrap.Lines(string.Empty, 10));
    }

    [Theory]
    [InlineData("", new[] { "" })]
    [InlineData("abc", new[] { "abc" })]
    [InlineData("abc def ", new[] { "abc ", "def " })]
    [InlineData("a verylongword", new[] { "a ", "veryl", "ongwo", "rd" })]
    public void TypedLines_Text_KeepsEveryCharacter(string text, string[] expected)
    {
        var lines = TextWrap.TypedLines(text, 5);

        Assert.Equal(expected, lines);
        Assert.Equal(text, string.Concat(lines));
    }
}
