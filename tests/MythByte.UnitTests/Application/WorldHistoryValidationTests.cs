using MythByte.Application.World.History;
using MythByte.Shared.Localization;
using MythByte.Shared.World;
using MythByte.Shared.World.History;

namespace MythByte.UnitTests.Application;

public class WorldHistoryValidationTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static TheoryData<WorldHistoryQuery> InvalidQueries => new(
        new WorldHistoryQuery { Skip = -1 },
        new WorldHistoryQuery { X = 1 },
        new WorldHistoryQuery { X = 1, Y = 1, Width = 0, Height = 2 },
        new WorldHistoryQuery { X = -1, Y = 1, Width = 1, Height = 2 },
        new WorldHistoryQuery { From = Now, To = Now },
        new WorldHistoryQuery { Layer = string.Empty });

    [Theory]
    [MemberData(nameof(InvalidQueries))]
    public void Validate_InvalidQuery_Throws(WorldHistoryQuery query)
    {
        var exception = Assert.Throws<ArgumentException>(query.Validate);

        Assert.Equal(WorldDocumentMessages.HistoryInvalid, TextErrors.TextOf(exception));
    }

    [Fact]
    public void Validate_RevertOfEverything_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(new WorldRevertRequest { Layer = "Ground", To = Now }.Validate);

        Assert.Equal(WorldDocumentMessages.RevertTooWide, TextErrors.TextOf(exception));
    }

    [Fact]
    public void Validate_RevertOfAnArea_IsAllowed()
    {
        new WorldRevertRequest { X = 0, Y = 0, Width = 1, Height = 1 }.Validate();
    }
}
