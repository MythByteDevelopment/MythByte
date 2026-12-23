using MythByte.Launcher.Distribution;

namespace MythByte.UnitTests.Launcher;

public class SemanticVersionTests
{
    [Theory]
    [InlineData("v1.2.3", "1.2.3")]
    [InlineData("1.2.3-beta.1", "1.2.3-beta.1")]
    [InlineData("0.0.0-dev+abc123", "0.0.0-dev")]
    [InlineData("1.2.3+abc123", "1.2.3")]
    public void Parse_ValidVersion_ReadsIt(string text, string expected)
    {
        Assert.Equal(expected, SemanticVersion.Parse(text)?.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData("1.2")]
    [InlineData("1.2.3.4")]
    [InlineData("99999999999.0.0")]
    public void Parse_InvalidVersion_ReturnsNull(string? text)
    {
        Assert.Null(SemanticVersion.Parse(text));
    }

    [Theory]
    [InlineData("1.0.1", "1.0.0")]
    [InlineData("1.10.0", "1.9.9")]
    [InlineData("2.0.0", "1.99.99")]
    [InlineData("1.0.0", "1.0.0-beta.1")]
    [InlineData("1.0.0-beta.2", "1.0.0-beta.1")]
    [InlineData("1.0.0-beta.10", "1.0.0-beta.9")]
    [InlineData("1.0.0-beta", "1.0.0-alpha")]
    [InlineData("1.0.0-beta.1", "1.0.0-beta")]
    [InlineData("1.0.0-beta", "1.0.0-1")]
    public void CompareTo_NewerVersion_IsGreater(string newer, string older)
    {
        var left = SemanticVersion.Parse(newer)!;
        var right = SemanticVersion.Parse(older)!;

        Assert.True(left.CompareTo(right) > 0);
        Assert.True(right.CompareTo(left) < 0);
    }

    [Fact]
    public void CompareTo_SameVersion_IsEqual()
    {
        Assert.Equal(0, SemanticVersion.Parse("v1.2.3")!.CompareTo(SemanticVersion.Parse("1.2.3")));
    }
}
