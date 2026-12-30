using MythByte.MapEditor.Documents;
using MythByte.MapEditor.History;

namespace MythByte.UnitTests.MapEditor;

public class HistoryTextTests
{
    [Fact]
    public void ReadDate_DayAsEnd_IncludesTheWholeDay()
    {
        var start = HistoryText.ReadDate("2026-12-30", false);
        var end = HistoryText.ReadDate(" 2026-12-30 ", true);

        Assert.Equal(new DateTime(2026, 12, 30).ToUniversalTime(), start);
        Assert.Equal(new DateTime(2026, 12, 31).ToUniversalTime(), end);
        Assert.Equal(start, HistoryText.ReadDate(HistoryText.Date(start), false));
    }

    [Fact]
    public void ReadDate_Empty_IsNoDate()
    {
        Assert.Null(HistoryText.ReadDate(" ", false));
    }

    [Fact]
    public void ReadDate_Unreadable_Throws()
    {
        Assert.Throws<ArgumentException>(() => HistoryText.ReadDate("30-12", false));
    }

    [Fact]
    public void Counts_TilesAndObjects_AreNamed()
    {
        Assert.Equal("2 tiles and 1 object", HistoryText.Counts([EditKey.Object(1), EditKey.Tile("Ground", 1), EditKey.Tile("Ground", 2)]));
    }
}
