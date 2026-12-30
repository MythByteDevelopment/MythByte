using MythByte.Application.World.History;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;

namespace MythByte.UnitTests.Application;

public class WorldRevertTests
{
    private static readonly Guid Mira = Guid.NewGuid();
    private static readonly Guid Tom = Guid.NewGuid();

    private readonly List<WorldEditInfo> _edits = [];

    private Guid Change(Guid user, string? before, string? after, string name = "spawnX", int day = 1)
    {
        var id = Guid.NewGuid();
        var change = new WorldChangeInfo(id, user, user == Mira ? "mira" : "tom", new DateTime(2026, 1, day, 0, 0, 0, DateTimeKind.Utc), WorldChangeKind.Edited, _edits.Count);
        _edits.Add(new WorldEditInfo(change, WorldEditKind.Property, name, 0, 0, 0, 1, null, null, before, after));
        return id;
    }

    private static HistoryTile Tile(string name) => new("../Tilesets/grass.tsj", "grass", 8, name.Length, name, 0);

    private void Tiles(Guid user, int x, string?[] before, string?[] after)
    {
        var change = new WorldChangeInfo(Guid.NewGuid(), user, user == Mira ? "mira" : "tom", default, WorldChangeKind.Edited, _edits.Count);
        _edits.Add(new WorldEditInfo(change, WorldEditKind.Tile, "Ground", 0, x, 2, before.Length, null, null, Write(before), Write(after)));

        static string? Write(string?[] names) => HistoryTiles.Write(names.Select(n => n is null ? null : Tile(n)).ToList());
    }

    private RevertPlan Plan(WorldHistoryFilter filter, bool includeNewer = false) => WorldRevert.Plan(_edits, filter, includeNewer);

    [Fact]
    public void Plan_OneChange_GivesTheValueFromBefore()
    {
        var change = Change(Mira, "1", "2");

        var plan = Plan(new WorldHistoryFilter { ChangeId = change });

        Assert.Equal(("spawnX", "1"), (Assert.Single(plan.Values).Name, plan.Values[0].Value));
        Assert.Equal(0, plan.Newer);
    }

    [Fact]
    public void Plan_ChangedLaterBySomeoneElse_IsLeftAloneUnlessChosen()
    {
        var change = Change(Mira, "1", "2");
        Change(Tom, "2", "3");
        var filter = new WorldHistoryFilter { ChangeId = change };

        var plan = Plan(filter);
        var all = Plan(filter, true);

        Assert.Empty(plan.Values);
        Assert.Equal((1, "tom"), (plan.Newer, Assert.Single(plan.NewerBy)));
        Assert.Equal("1", Assert.Single(all.Values).Value);
    }

    [Fact]
    public void Plan_ChangedBeforeAndAfterSomeoneElse_GivesTheOthersValue()
    {
        Change(Mira, "1", "2");
        Change(Tom, "2", "3");
        Change(Mira, "3", "4");

        Assert.Equal("3", Assert.Single(Plan(new WorldHistoryFilter { UserId = Mira }).Values).Value);
    }

    [Fact]
    public void Plan_PersonInAPeriod_LeavesTheirOtherDays()
    {
        Change(Mira, "1", "2", "a", 1);
        Change(Mira, "1", "2", "b", 2);
        Change(Mira, "1", "2", "c", 3);
        var filter = new WorldHistoryFilter { UserId = Mira, From = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), To = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc) };

        Assert.Equal("b", Assert.Single(Plan(filter).Values).Name);
    }

    [Fact]
    public void Plan_AlreadyTurnedBack_HasNothingLeft()
    {
        var change = Change(Mira, "1", "2");
        Change(Tom, "2", "1");

        var plan = Plan(new WorldHistoryFilter { ChangeId = change });

        Assert.Empty(plan.Values);
        Assert.Equal(0, plan.Newer);
    }

    [Fact]
    public void Plan_Area_CutsTheTilesAtItsEdge()
    {
        Tiles(Mira, 0, ["a", null, "b", "a"], ["c", "c", "c", "c"]);

        var plan = Plan(new WorldHistoryFilter { Area = new WorldArea(1, 0, 2, 5) });

        Assert.Equal([(1, null), (2, "b")], plan.Values.Select(v => (v.X, v.Value?.ToString())));
    }

    [Fact]
    public void Plan_PartPaintedOverLater_LeavesOnlyThatPart()
    {
        Tiles(Mira, 0, [null, null, null], ["c", "c", "c"]);
        Tiles(Tom, 1, ["c"], ["d"]);

        var plan = Plan(new WorldHistoryFilter { UserId = Mira });

        Assert.Equal([0, 2], plan.Values.Select(v => v.X));
        Assert.Equal(1, plan.Newer);
    }

    [Fact]
    public void ToBatch_TilesInARow_BecomeOneRunPerTile()
    {
        Tiles(Mira, 0, ["a", "a", null], ["c", "c", "c"]);

        var batch = Plan(new WorldHistoryFilter { UserId = Mira }).ToBatch(10);

        Assert.Equal([20, 2, 0, 22, 1, -1], Assert.Single(batch.TileEdits).Runs);
        Assert.Equal("a", Assert.Single(batch.Tiles).Name);
        Assert.Equal(8, Assert.Single(batch.Tilesets).TileCount);
    }
}
