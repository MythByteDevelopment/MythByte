using Microsoft.Xna.Framework;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Live;
using MythByte.Shared.Maps;
using MythByte.Shared.World.History;

namespace MythByte.UnitTests.MapEditor;

public class MapHistoryTests : IDisposable
{
    private const string Ground = MapLayers.Ground;
    private const int Grass = 0;
    private const int Path = 1;
    private const int Water = 3;

    private readonly EditorFixture _fixture = new();
    private readonly LiveSession _miraLive;
    private readonly MapDocument _mira;

    public MapHistoryTests()
    {
        _fixture.Storage.NewMap("town", 10, 8);
        _miraLive = new LiveSession(_fixture.Server.Connect("mira"), new LiveBatchFormat(_fixture.Paths), _fixture.Paths, _fixture.Tilesets, _fixture.Options);
        _mira = _miraLive.Show(_miraLive.OpenAsync(_fixture.Api.Document("town").Id).Result.Value!);
        _fixture.Session.Tool = EditorTool.History;
        Settle();
    }

    private MapDocument Mine => _fixture.Session.Document!;
    private MythByte.MapEditor.History.MapHistory Sut => _fixture.History;

    public void Dispose() => _fixture.Dispose();

    private void Settle()
    {
        for (var i = 0; i < 10; i++)
        {
            _fixture.Update();
            _miraLive.Update(0.1f);
        }

        Sut.Update(10);
        Sut.Update(10);
        Assert.False(Mine.Edits.HasPending || _mira.Edits.HasPending);
    }

    private void Paint(MapDocument map, int? tile, params (int X, int Y)[] cells)
    {
        map.BeginStroke();
        foreach (var (x, y) in cells)
            map.SetTile(Ground, x, y, tile is { } id ? _fixture.Tile("Outdoor/grass", id) : null);
        map.EndStroke();
        Settle();
    }

    private int?[] Tiles(params (int X, int Y)[] cells) => cells.Select(c => Mine.TileAt(Ground, c.X, c.Y)?.TileId).ToArray();

    private void Preview(Action start)
    {
        start();
        Sut.Update(0);
    }

    private void Apply()
    {
        Sut.ApplyPreview();
        Settle();
        Assert.Equal(Mine.Objects.Count, _mira.Objects.Count);
        for (var i = 0; i < 80; i++)
            Assert.Equal(Mine.TileAt(Ground, i % 10, i / 10), _mira.TileAt(Ground, i % 10, i / 10));
    }

    private void PreviewChange(string by, int index = 0)
    {
        Sut.SelectedChangeId = Sut.Changes.Where(c => c.By == by).ElementAt(index).Id;
        Preview(Sut.PreviewSelected);
    }

    [Fact]
    public void Update_StrokeSentInParts_IsOneChangeInTheList()
    {
        Mine.BeginStroke();
        for (var x = 0; x < 5; x++)
        {
            Mine.SetTile(Ground, x, 0, _fixture.Tile("Outdoor/grass", Path));
            for (var i = 0; i < 3; i++)
                _fixture.Update();
        }

        Mine.EndStroke();
        Settle();

        Assert.True(_fixture.Connection.Sent.Count >= 5);
        Assert.Equal([WorldChangeType.Edited, WorldChangeType.Created], Sut.Changes.Select(c => c.Type));
        Assert.Equal(new WorldChangePart(Ground, 5), Assert.Single(Sut.Changes[0].Parts));
    }

    [Fact]
    public void PreviewSelected_OneChange_ChangesNothingUntilItIsApplied()
    {
        Paint(_mira, Grass, (0, 0), (1, 0));
        Paint(_mira, Water, (1, 0), (2, 0));

        PreviewChange("mira");
        Assert.Equal(2, Sut.Preview!.Changes.Count);
        Assert.Equal([Grass, Water, Water], Tiles((0, 0), (1, 0), (2, 0)));
        Apply();

        Assert.Equal([Grass, Grass, null], Tiles((0, 0), (1, 0), (2, 0)));
        Assert.Equal((WorldChangeType.TurnedBack, "dev"), (Sut.Changes[0].Type, Sut.Changes[0].By));
    }

    [Fact]
    public void ApplyPreview_TurnedBack_CanBeTurnedBackItselfAndUndone()
    {
        Paint(_mira, Water, (0, 0));
        PreviewChange("mira");
        Apply();
        Assert.Equal([null], Tiles((0, 0)));

        PreviewChange("dev");
        Apply();
        Assert.Equal([Water], Tiles((0, 0)));

        _fixture.Session.Undo();
        Settle();
        Assert.Equal([null], Tiles((0, 0)));
    }

    [Fact]
    public void PreviewSelected_PartChangedLater_LeavesItUnlessChosen()
    {
        Paint(_mira, Water, (0, 0), (1, 0));
        Paint(Mine, Path, (1, 0));

        PreviewChange("mira");
        Assert.Equal((1, "dev"), (Sut.Preview!.Newer, Assert.Single(Sut.Preview.NewerBy)));
        Assert.Single(Sut.Preview.Changes);
        Preview(Sut.ToggleNewer);
        Assert.Equal(2, Sut.Preview!.Changes.Count);
        Preview(Sut.ToggleNewer);
        Apply();

        Assert.Equal([null, Path], Tiles((0, 0), (1, 0)));
    }

    [Fact]
    public void ApplyPreview_ChangedBySomeoneElseDuringThePreview_StaysAsItIs()
    {
        Paint(_mira, Water, (0, 0), (1, 0));
        PreviewChange("mira");

        Paint(_mira, Path, (1, 0));
        Apply();

        Assert.Equal([null, Path], Tiles((0, 0), (1, 0)));
        Assert.Contains("1 changed in the meantime", _fixture.Session.Status);
    }

    [Fact]
    public void ApplyPreview_ChangeOfSomeoneElseStillOnItsWay_StaysAsItIs()
    {
        Paint(_mira, Water, (0, 0));
        PreviewChange("mira");
        _fixture.Connection.IsDelayed = true;
        _mira.BeginStroke();
        _mira.SetTile(Ground, 0, 0, _fixture.Tile("Outdoor/grass", Path));
        _mira.EndStroke();
        for (var i = 0; i < 5; i++)
            _miraLive.Update(0.1f);

        Sut.ApplyPreview();
        for (var i = 0; i < 5; i++)
        {
            _fixture.Update();
            _fixture.Connection.DeliverBatch();
            _fixture.Connection.DeliverEvents();
        }

        Settle();
        Assert.Equal([Path], Tiles((0, 0)));
        Assert.Equal(Path, _mira.TileAt(Ground, 0, 0)!.TileId);
    }

    [Fact]
    public void PreviewShown_PersonInAPeriod_TurnsBackOnlyThose()
    {
        Paint(_mira, Water, (0, 0));
        _fixture.Server.Time.Now += TimeSpan.FromDays(1);
        var from = _fixture.Server.Time.Now.UtcDateTime;
        Paint(_mira, Water, (1, 0));
        Paint(_mira, Path, (1, 0), (2, 0));
        Paint(Mine, Water, (3, 0));
        _fixture.Server.Time.Now += TimeSpan.FromDays(1);
        Paint(_mira, Water, (4, 0));

        Assert.False(Sut.CanRevertShown);
        Sut.FilterPerson(Sut.People.Single(p => p.Name == "mira"));
        Sut.FilterDates(from, from.AddDays(1));
        Sut.Update(0);
        Assert.Equal(2, Sut.Changes.Count);
        Preview(Sut.PreviewShown);
        Apply();

        Assert.Equal([Water, null, null, Water, Water], Tiles((0, 0), (1, 0), (2, 0), (3, 0), (4, 0)));
    }

    [Fact]
    public void PreviewShown_Area_TurnsBackOnlyInsideIt()
    {
        Paint(_mira, Water, (0, 0), (1, 0), (2, 0), (1, 1));
        Paint(Mine, Path, (5, 5));

        Sut.FilterArea(new Rectangle(1, 0, 2, 2));
        Sut.Update(0);
        Assert.Single(Sut.Changes);
        Preview(Sut.PreviewShown);
        Apply();

        Assert.Equal([Water, null, null, null, Path], Tiles((0, 0), (1, 0), (2, 0), (1, 1), (5, 5)));
    }

    [Fact]
    public void FilterLayer_Collision_ShowsOnlyThoseChanges()
    {
        Paint(_mira, Water, (0, 0));
        _mira.SetSpawn(1, 1);
        Settle();

        Sut.FilterLayer(WorldHistorySelection.SettingsLayer);
        Sut.Update(0);
        Assert.Equal(WorldHistorySelection.SettingsLayer, Assert.Single(Assert.Single(Sut.Changes).Parts).Layer);
        Sut.FilterLayer(MapLayers.Collision);
        Sut.Update(0);
        Assert.Empty(Sut.Changes);
    }

    [Fact]
    public void ListDeletedObjects_Chosen_BringsTheObjectBack()
    {
        var sign = _mira.AddObject(MapObjectTypes.Sign, 128, 64, 64, 64, new Dictionary<string, string> { ["text"] = "Hi" });
        Settle();
        _mira.UpdateObject(_mira.Objects.Single() with { Name = "Board" });
        Settle();
        _mira.DeleteObject(sign.Id);
        Settle();
        Assert.Empty(Mine.Objects);
        IReadOnlyList<WorldDeletedObject> deleted = [];

        Sut.ListDeletedObjects(d => deleted = d);
        Sut.Update(0);
        var found = Assert.Single(deleted);
        Assert.Equal(("sign 'Board' at 2, 1", "mira"), (found.Description, found.By));
        Preview(() => Sut.PreviewObject(found));
        Apply();

        var restored = Assert.Single(Mine.Objects);
        Assert.Equal((sign.Id, "Board", 128d, "Hi"), (restored.Id, restored.Name, restored.X, restored.Properties["text"]));
        Sut.ListDeletedObjects(d => deleted = d);
        Sut.Update(0);
        Assert.Empty(deleted);
    }

    [Fact]
    public void ShowCell_TileAndObject_ListsEveryChangeNewestFirst()
    {
        Paint(_mira, Grass, (2, 1));
        Paint(Mine, Water, (2, 1));
        var sign = _mira.AddObject(MapObjectTypes.Sign, 128, 64, 64, 64, new Dictionary<string, string>());
        Settle();

        Sut.ShowCell(new Point(2, 1), sign.Id);
        Sut.Update(0);

        Assert.Equal(
            [("mira", MapLayers.Objects, null, "sign at 2, 1"), ("dev", Ground, "grass", "water"), ("mira", Ground, null, "grass"), ("dev", null, null, null)],
            Sut.CellChanges.Select(c => (c.By, c.Layer, c.Before, c.After)));
    }

    [Fact]
    public void ToggleBlame_ChangedAndUntouchedTiles_BelongToTheLastPersonAndTheCreator()
    {
        Paint(_mira, Grass, (2, 1), (3, 1));
        Paint(Mine, Water, (3, 1));

        Sut.ToggleBlame();
        Sut.Update(0);

        var blame = Sut.Blame!;
        Assert.Equal(["mira", "dev", "dev"], new[] { (2, 1), (3, 1), (9, 7) }.Select(c => blame.People[blame.PersonAt(c.Item1, c.Item2)].Name));
        Paint(_mira, Grass, (9, 7));
        Assert.Equal("mira", Sut.Blame!.People[Sut.Blame.PersonAt(9, 7)].Name);
    }

    [Fact]
    public void Update_OtherToolChosenDuringThePreview_CancelsIt()
    {
        Paint(_mira, Water, (0, 0));
        PreviewChange("mira");

        _fixture.Session.Tool = EditorTool.Paint;
        Sut.Update(0);

        Assert.Null(Sut.Preview);
        Assert.Null(Mine.ChangedKeys);
    }

    [Fact]
    public void PreviewSelected_CreationOfTheMap_HasNothingToTurnBack()
    {
        PreviewChange("dev");

        Assert.Null(Sut.Preview);
        Assert.StartsWith("There is nothing to turn back", _fixture.Session.Status);
    }
}
