using MythByte.Shared.Validation;
using MythByte.Shared.World.Notes;

namespace MythByte.UnitTests.Shared;

public class MapNoteRulesTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("  ", false)]
    [InlineData("two\nlines", false)]
    [InlineData("Fix the well", true)]
    public void TextProblem_PerText_AllowsOnlyReadableText(string? text, bool valid)
    {
        Assert.Equal(valid, MapNoteRules.TextProblem(text) is null);
    }

    [Fact]
    public void TextProblem_AroundTheMaximum_RejectsOnlyLonger()
    {
        Assert.Null(MapNoteRules.TextProblem(new string('a', FieldLimits.MapNoteTextMaxLength)));
        Assert.NotNull(MapNoteRules.TextProblem(new string('a', FieldLimits.MapNoteTextMaxLength + 1)));
    }

    [Theory]
    [InlineData(0, 0, 1, 1, true)]
    [InlineData(0, 0, 500, 500, true)]
    [InlineData(499, 499, 1, 1, true)]
    [InlineData(499, 0, 2, 1, false)]
    [InlineData(0, 499, 1, 2, false)]
    [InlineData(-1, 0, 1, 1, false)]
    [InlineData(0, 0, 0, 1, false)]
    [InlineData(int.MaxValue, 0, int.MaxValue, 1, false)]
    public void AreaProblem_PerArea_AllowsOnlyPlacesThatFit(int x, int y, int width, int height, bool valid)
    {
        Assert.Equal(valid, MapNoteRules.AreaProblem(new MapNoteArea { X = x, Y = y, Width = width, Height = height }) is null);
    }
}
