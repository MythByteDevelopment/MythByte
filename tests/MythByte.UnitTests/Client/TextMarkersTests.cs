using MythByte.Client.Rendering.Fonts;

namespace MythByte.UnitTests.Client;

public class TextMarkersTests
{
    [Theory]
    [InlineData("[b]Sword[/b]", "\uE000Sword\uE001")]
    [InlineData("5 [coin] [heart] [star]", "5 \uE010 \uE011 \uE012")]
    [InlineData("[left][right][up][down]", "\uE013\uE014\uE015\uE016")]
    public void Parse_KnownMarkers_AreReplaced(string text, string expected)
    {
        var result = TextMarkers.Parse(text);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("[sword]")]
    [InlineData("a [ b ] c")]
    [InlineData("[B]")]
    public void Parse_OtherBrackets_StayTheSame(string text)
    {
        var result = TextMarkers.Parse(text);

        Assert.Equal(text, result);
    }
}
