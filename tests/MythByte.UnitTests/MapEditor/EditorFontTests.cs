using MythByte.MapEditor.Rendering;

namespace MythByte.UnitTests.MapEditor;

public class EditorFontTests
{
    private const string Text = "Save the map before closing";

    [Fact]
    public void Shorten_TextThatFits_IsUnchanged()
    {
        Assert.Equal(Text, EditorFont.Shorten(Text, EditorFont.MeasureWidth(Text, 2), 2));
    }

    [Fact]
    public void Shorten_LongText_FitsAndEndsWithDots()
    {
        var result = EditorFont.Shorten(Text, 100, 2);

        Assert.EndsWith("...", result);
        Assert.InRange(EditorFont.MeasureWidth(result, 2), 1, 100);
    }

    [Fact]
    public void EndThatFits_LongText_KeepsTheEnd()
    {
        var result = EditorFont.EndThatFits(Text, 80, 2);

        Assert.EndsWith("closing", result);
        Assert.InRange(EditorFont.MeasureWidth(result, 2), 1, 80);
    }

    [Fact]
    public void CharactersThatFit_NoRoom_IsZero()
    {
        Assert.Equal(0, EditorFont.CharactersThatFit(Text, 0, 2));
    }
}
