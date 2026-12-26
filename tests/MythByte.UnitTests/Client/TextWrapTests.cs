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
}
