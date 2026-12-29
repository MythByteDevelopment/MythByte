using System.Diagnostics;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Live;
using MythByte.Shared.Maps;
using MythByte.Shared.World.Live;

namespace MythByte.UnitTests.MapEditor;

public class LiveSessionTests : IDisposable
{
    private const string Ground = MapLayers.Ground;

    private readonly EditorFixture _fixture = new();
    private readonly Editor _dev;
    private readonly Editor _mira;

    public LiveSessionTests()
    {
        _fixture.Storage.NewMap("town", 10, 8);
        _dev = Join("dev");
        _mira = Join("mira");
    }

    public void Dispose() => _fixture.Dispose();

    private sealed record Editor(FakeLiveConnection Connection, LiveSession Live, MapDocument Map)
    {
        public void Update(float seconds = 0.1f) => Live.Update(seconds);
    }

    private Editor Join(string name)
    {
        var connection = _fixture.Server.Connect(name);
        var live = new LiveSession(connection, new LiveBatchFormat(_fixture.Paths), _fixture.Paths, _fixture.Tilesets, _fixture.Options);
        return new Editor(connection, live, Show(live, "town"));
    }

    private MapDocument Show(LiveSession live, string map) => live.Show(live.OpenAsync(_fixture.Api.Document(map).Id).GetAwaiter().GetResult().Value!);

    private static void Settle(params Editor[] editors)
    {
        for (var i = 0; i < 200; i++)
        {
            foreach (var editor in editors)
            {
                editor.Update(20);
                editor.Connection.DeliverBatch();
                editor.Connection.DeliverEvents();
            }
        }

        Assert.All(editors, e => Assert.True(e.Live.IsLive));
        Assert.All(editors, e => Assert.False(e.Map.Edits.HasPending));
    }

    private void Paint(Editor editor, int x, int y, int? tile, string tileset = "Outdoor/grass")
    {
        editor.Map.BeginStroke();
        editor.Map.SetTile(Ground, x, y, tile is { } id ? _fixture.Tile(tileset, id) : null);
        editor.Map.EndStroke();
    }

    private static int? TileAt(Editor editor, int x, int y) => editor.Map.TileAt(Ground, x, y)?.TileId;

    private TileMap OnServer()
    {
        _fixture.Server.World.SaveChangesAsync().GetAwaiter().GetResult();
        return ServerMapFormat.Read(_fixture.Api.Document("town").Content, "town", _fixture.Paths.Maps);
    }

    private static string Describe(TileMap map)
    {
        var lines = new List<string>();
        foreach (var layer in map.Layers.OrderBy(l => l.Name, StringComparer.Ordinal))
        {
            for (var i = 0; i < map.Width * map.Height; i++)
            {
                var gid = layer.GidAt(i % map.Width, i / map.Width);
                if (map.OwnerOf(gid) is { } tileset)
                    lines.Add($"{layer.Name} {i} {tileset.Name} {gid - tileset.FirstGid}");
            }
        }

        lines.AddRange(map.ObjectLayers.SelectMany(l => l.Objects).OrderBy(o => o.Y).ThenBy(o => o.Id).Select(o => $"{o.Id} {o.Type} {o.Name} {o.X} {o.Y}"));
        lines.Add(map.Spawn.ToString());
        return string.Join('\n', lines);
    }

    [Fact]
    public void Paint_ByOnePerson_IsVisibleToEveryoneWithinHalfASecond()
    {
        Paint(_dev, 2, 3, 1);

        _dev.Update(0.1f);
        _mira.Update(0.1f);

        Assert.Equal(1, TileAt(_mira, 2, 3));
    }

    [Fact]
    public void Paint_StrokeStillGoingOn_IsAlreadyVisibleToOthers()
    {
        _dev.Map.BeginStroke();
        _dev.Map.SetTile(Ground, 1, 1, _fixture.Tile("Outdoor/grass", 2));
        _dev.Update();
        _mira.Update();
        Assert.Equal(2, TileAt(_mira, 1, 1));

        _dev.Map.SetTile(Ground, 2, 1, _fixture.Tile("Outdoor/grass", 2));
        _dev.Map.EndStroke();
        Settle(_dev, _mira);

        Assert.Equal(2, TileAt(_mira, 2, 1));
        _dev.Map.Edits.Undo();
        Settle(_dev, _mira);
        Assert.Null(TileAt(_mira, 1, 1));
        Assert.Null(TileAt(_mira, 2, 1));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Paint_SameTileAtTheSameTime_LastOneTheServerGetsWins(bool devFirst)
    {
        _dev.Connection.IsDelayed = _mira.Connection.IsDelayed = true;
        Paint(_dev, 4, 4, 1);
        Paint(_mira, 4, 4, 2);
        _dev.Update();
        _mira.Update();

        (devFirst ? _dev : _mira).Connection.DeliverBatch();
        (devFirst ? _mira : _dev).Connection.DeliverBatch();
        Settle(_dev, _mira);

        var expected = devFirst ? 2 : 1;
        Assert.Equal((expected, expected), (TileAt(_dev, 4, 4), TileAt(_mira, 4, 4)));
        Assert.Equal(expected + 1, OnServer().Layer(Ground)!.GidAt(4, 4));
    }

    [Fact]
    public void Undo_SomeoneElsePaintedOverPart_LeavesTheirWork()
    {
        _dev.Map.BeginStroke();
        _dev.Map.SetTile(Ground, 0, 0, _fixture.Tile("Outdoor/grass", 1));
        _dev.Map.SetTile(Ground, 1, 0, _fixture.Tile("Outdoor/grass", 1));
        _dev.Map.EndStroke();
        Settle(_dev, _mira);
        Paint(_mira, 1, 0, 3);
        Settle(_dev, _mira);

        Assert.True(_dev.Map.Edits.Undo());
        Settle(_dev, _mira);

        Assert.Equal((null, 3), (TileAt(_mira, 0, 0), TileAt(_mira, 1, 0)));
        Assert.Equal((null, 3), (TileAt(_dev, 0, 0), TileAt(_dev, 1, 0)));
    }

    [Fact]
    public void Undo_SomeoneElsePaintedTheSameTile_LeavesTheirWork()
    {
        Paint(_dev, 0, 0, 1);
        Settle(_dev, _mira);
        Paint(_mira, 0, 0, null);
        Paint(_mira, 0, 0, 1);
        _mira.Map.Edits.Undo();
        Paint(_mira, 0, 0, 1);
        Settle(_dev, _mira);

        Assert.False(_dev.Map.Edits.Undo());
        Settle(_dev, _mira);

        Assert.Equal(1, TileAt(_mira, 0, 0));
    }

    [Fact]
    public void Undo_WhileNewerWorkIsOnItsWay_LeavesTheirWork()
    {
        Paint(_dev, 0, 0, 1);
        Settle(_dev, _mira);
        _dev.Connection.IsDelayed = true;
        Paint(_mira, 0, 0, 3);
        _mira.Update();

        Assert.True(_dev.Map.Edits.Undo());
        _dev.Update();
        Settle(_dev, _mira);

        Assert.Equal((3, 3), (TileAt(_dev, 0, 0), TileAt(_mira, 0, 0)));
    }

    [Fact]
    public void Undo_OwnEditOverSomeoneElses_BringsTheirsBack()
    {
        Paint(_dev, 0, 0, 1);
        Settle(_dev, _mira);
        Paint(_mira, 0, 0, 2);
        Settle(_dev, _mira);
        Paint(_dev, 0, 0, 3);
        Settle(_dev, _mira);

        _dev.Map.Edits.Undo();
        Settle(_dev, _mira);
        Assert.Equal(2, TileAt(_mira, 0, 0));

        Assert.False(_dev.Map.Edits.Undo());
        Settle(_dev, _mira);
        Assert.Equal(2, TileAt(_mira, 0, 0));
    }

    [Fact]
    public void Undo_EditThatCrossedSomeoneElses_BringsTheirsBack()
    {
        _dev.Connection.IsDelayed = true;
        Paint(_dev, 0, 0, 1);
        _dev.Update();
        Paint(_mira, 0, 0, 2);
        _mira.Update();
        _dev.Connection.DeliverBatch();
        Settle(_dev, _mira);
        Assert.Equal(1, TileAt(_mira, 0, 0));

        _dev.Map.Edits.Undo();
        Settle(_dev, _mira);

        Assert.Equal((2, 2), (TileAt(_dev, 0, 0), TileAt(_mira, 0, 0)));
    }

    [Fact]
    public void Redo_SomeoneElseChangedIt_LeavesTheirWork()
    {
        Paint(_dev, 0, 0, 1);
        _dev.Map.Edits.Undo();
        Settle(_dev, _mira);
        Paint(_mira, 0, 0, 2);
        Settle(_dev, _mira);

        Assert.False(_dev.Map.Edits.Redo());
        Settle(_dev, _mira);

        Assert.Equal(2, TileAt(_dev, 0, 0));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Reconnect_EditsWaiting_SendsThemAndGetsTheOthers(bool lastBatchArrived)
    {
        _dev.Connection.IsDelayed = true;
        Paint(_dev, 0, 0, 1);
        _dev.Update();
        _dev.Connection.IsReachable = false;
        _dev.Connection.Drop(lastBatchArrived);
        Paint(_dev, 1, 0, 1);
        Paint(_mira, 2, 0, 2);
        _mira.Update();
        _dev.Update();
        Assert.False(_dev.Live.IsLive);
        Assert.Equal(2, _dev.Map.Edits.PendingCount);

        _dev.Connection.IsReachable = true;
        Settle(_dev, _mira);

        Assert.Equal((1, 1, 2), (TileAt(_mira, 0, 0), TileAt(_mira, 1, 0), TileAt(_mira, 2, 0)));
        Assert.Equal((1, 1, 2), (TileAt(_dev, 0, 0), TileAt(_dev, 1, 0), TileAt(_dev, 2, 0)));
        _dev.Map.Edits.Undo();
        _dev.Map.Edits.Undo();
        Settle(_dev, _mira);
        Assert.Equal((null, null, 2), (TileAt(_mira, 0, 0), TileAt(_mira, 1, 0), TileAt(_mira, 2, 0)));
    }

    [Fact]
    public void Undo_WhileOfflineAndSomeoneElseChangedIt_LeavesTheirWork()
    {
        Paint(_dev, 0, 0, 1);
        Settle(_dev, _mira);
        _dev.Connection.IsReachable = false;
        _dev.Connection.Drop(true);
        _dev.Update();
        _dev.Map.Edits.Undo();
        Paint(_mira, 0, 0, 3);
        _mira.Update();

        _dev.Connection.IsReachable = true;
        Settle(_dev, _mira);

        Assert.Equal((3, 3), (TileAt(_dev, 0, 0), TileAt(_mira, 0, 0)));
    }

    [Fact]
    public void Reconnect_ServerCrashedBeforeSaving_SendsTheLostEditsAgain()
    {
        Paint(_dev, 0, 0, 1);
        Settle(_dev, _mira);
        OnServer();
        _dev.Update();
        Paint(_dev, 1, 0, 2);
        Settle(_dev, _mira);

        _dev.Connection.Drop(true);
        _mira.Connection.Drop(true);
        _fixture.Server.RestartWithoutSaving();
        Settle(_dev, _mira);

        Assert.Equal((1, 2), (TileAt(_mira, 0, 0), TileAt(_mira, 1, 0)));
        Assert.NotEqual(0, OnServer().Layer(Ground)!.GidAt(1, 0));
    }

    [Fact]
    public void Objects_PlacedAtTheSameTime_BothStayAndHaveTheSameOrder()
    {
        _dev.Connection.IsDelayed = _mira.Connection.IsDelayed = true;
        var first = _dev.Map.AddObject(MapObjectTypes.Npc, 0, 0, 64, 64, new Dictionary<string, string> { ["npc"] = "smith" });
        _mira.Map.AddObject(MapObjectTypes.Sign, 0, 0, 64, 64, new Dictionary<string, string>());
        _dev.Update();
        _mira.Update();
        _mira.Connection.DeliverBatch();
        Settle(_dev, _mira);

        Assert.Equal(2, _dev.Map.Objects.Count);
        Assert.Equal(_dev.Map.Objects.Select(o => o.Id), _mira.Map.Objects.Select(o => o.Id));
        Assert.Equal("smith", _mira.Map.Objects.Single(o => o.Id == first.Id).Properties["npc"]);

        _mira.Map.DeleteObject(first.Id);
        Settle(_dev, _mira);
        Assert.Single(_dev.Map.Objects);
        _mira.Map.Edits.Undo();
        Settle(_dev, _mira);
        Assert.Equal(2, _dev.Map.Objects.Count);
    }

    [Fact]
    public void Spawn_SetByTwoPeople_IsAlwaysOneOfTheirChoices()
    {
        _dev.Map.SetSpawn(7, 4);
        _mira.Map.SetSpawn(5, 6);

        Settle(_dev, _mira);

        Assert.Equal((5, 6), _dev.Map.Map.Spawn);
        Assert.Equal((5, 6), _mira.Map.Map.Spawn);
    }

    [Fact]
    public void People_JoinMoveAndLeave_AreShownToOthers()
    {
        _mira.Live.ShowCursor(new LiveCursor(MapLayers.Decoration, 3, 2));
        _mira.Update(1);
        _dev.Update();

        var shown = Assert.Single(_dev.Live.Others, p => p.Name == "mira");
        Assert.Equal(new LiveCursor(MapLayers.Decoration, 3, 2), shown.Cursor);
        Assert.Equal(_dev.Live.People.Count(), _dev.Live.People.Select(p => p.Color).Distinct().Count());

        _mira.Connection.Drop(true);
        _dev.Update();
        Assert.DoesNotContain(_dev.Live.People, p => p.Name == "mira");
    }

    [Fact]
    public void Edit_OtherPersonHasNewerTileset_ShowsTheTileByNameOrAsMissing()
    {
        _fixture.AddTileset("Outdoor/grass", 9, 3, 64, 64, "ice", "grass", "path", "path_b", "water", "sand", "stone", "mud", "snow");
        var newer = new TilesetLibrary(_fixture.Paths);
        newer.Refresh();
        var connection = _fixture.Server.Connect("tom");
        var live = new LiveSession(connection, new LiveBatchFormat(_fixture.Paths), _fixture.Paths, newer, _fixture.Options);
        var tom = new Editor(connection, live, Show(live, "town"));
        Paint(_dev, 0, 0, 0);
        Settle(_dev, _mira, tom);

        Paint(tom, 1, 0, 1);
        Paint(tom, 2, 0, 0);
        Settle(_dev, _mira, tom);

        Assert.Equal(1, TileAt(tom, 0, 0));
        Assert.Equal((0, 0), (TileAt(_dev, 0, 0), TileAt(_dev, 1, 0)));
        Assert.Equal(new MissingTile("grass", "ice", Ground, 2, 0), Assert.Single(_dev.Map.MissingTiles));
        Assert.Equal(["Ground 0 grass 1", "Ground 1 grass 1", "Ground 2 grass 0"], Describe(OnServer()).Split('\n').Take(3));
    }

    [Fact]
    public void Edit_TwoTilesetsWithTheSameName_UndoesTheSecond()
    {
        _fixture.AddTileset("Outdoor/Snow/grass", 2, 2, 64, 64, "snow_a", "snow_b");
        _fixture.Tilesets.Refresh();
        _dev.Connection.IsDelayed = true;
        var refused = new List<string>();
        _dev.Live.Refused += refused.Add;
        Paint(_dev, 0, 0, 0, "Outdoor/Snow/grass");
        _dev.Update();
        Paint(_mira, 1, 0, 1);
        _mira.Update();
        _dev.Connection.DeliverBatch();
        _dev.Update();

        Assert.Single(refused);
        Assert.Null(TileAt(_dev, 0, 0));
    }

    [Fact]
    public void Fill_BigMapByTwoPeople_StaysFastAndArrivesInParts()
    {
        _fixture.Storage.NewMap("world", 500, 500);
        var editors = new[] { "a", "b" }.Select(name =>
        {
            var connection = _fixture.Server.Connect(name);
            var live = new LiveSession(connection, new LiveBatchFormat(_fixture.Paths), _fixture.Paths, _fixture.Tilesets, _fixture.Options);
            return new Editor(connection, live, Show(live, "world"));
        }).ToArray();

        for (var i = 0; i < editors.Length; i++)
        {
            var brush = new[] { _fixture.Tile("Outdoor/grass", i), _fixture.Tile("Outdoor/grass", i + 1) };
            editors[i].Map.BeginStroke();
            for (var cell = 0; cell < 250_000; cell++)
                editors[i].Map.SetTile(Ground, cell % 500, cell / 500, brush[cell % 2]);
            editors[i].Map.EndStroke();
        }

        var frames = 0;
        var watch = Stopwatch.StartNew();
        for (; frames < 2000 && editors.Any(e => e.Map.Edits.HasPending); frames++)
        {
            foreach (var editor in editors)
                editor.Update(0.016f);
        }

        var perFrame = watch.Elapsed / frames;
        Settle(editors);
        Assert.Equal(Describe(editors[0].Map.Map), Describe(editors[1].Map.Map));
        Assert.All(editors[0].Connection.Sent, b => Assert.True(LiveBatchRules.IsValid(b)));
        Assert.True(perFrame < TimeSpan.FromMilliseconds(200), $"A frame took {perFrame.TotalMilliseconds} ms.");
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Edit_RandomWorkDelaysAndCrashes_EveryoneEndsWithTheSameMap(int seed)
    {
        var random = new Random(seed);
        var editors = new[] { _dev, _mira, Join("tom") };
        foreach (var editor in editors)
            editor.Connection.IsDelayed = true;

        for (var step = 0; step < 400; step++)
        {
            var editor = editors[random.Next(editors.Length)];
            Act(editor, random);
            if (seed % 3 == 0 && random.Next(150) == 0)
                Crash(editors, random);
        }

        foreach (var editor in editors)
        {
            editor.Connection.IsReachable = true;
            editor.Map.EndStroke();
        }

        Settle(editors);
        var expected = Describe(OnServer());
        Assert.All(editors, e => Assert.Equal(expected, Describe(TilesetSpacing.Compact(e.Map.Map))));
        Assert.Equal(expected, Describe(TilesetSpacing.Compact(Join("late").Map.Map)));
    }

    public static TheoryData<int> Seeds => new(Enumerable.Range(1, 40));

    private void Crash(Editor[] editors, Random random)
    {
        if (random.Next(2) == 0)
            OnServer();
        foreach (var editor in editors)
            editor.Connection.Drop(random.Next(2) == 0);
        _fixture.Server.RestartWithoutSaving();
    }

    private void Act(Editor editor, Random random)
    {
        var x = random.Next(3);
        var y = random.Next(2);
        switch (random.Next(20))
        {
            case < 5 when !editor.Map.IsStroking:
                Paint(editor, x, y, random.Next(4) == 0 ? null : random.Next(8), "Outdoor/grass");
                break;
            case 5 when !editor.Map.IsStroking:
                Paint(editor, x, y, random.Next(2), "Outdoor/Town/house");
                break;
            case 6 when editor.Map.IsStroking:
                editor.Map.EndStroke();
                break;
            case 6:
                editor.Map.BeginStroke();
                break;
            case 7 when editor.Map.IsStroking:
                editor.Map.SetTile(Ground, x, y, _fixture.Tile("Outdoor/grass", random.Next(8)));
                break;
            case < 10:
                editor.Map.Edits.Undo();
                break;
            case 10:
                editor.Map.Edits.Redo();
                break;
            case 11 when !editor.Map.IsStroking:
                ChangeObjects(editor, random);
                break;
            case 12 when !editor.Map.IsStroking:
                editor.Map.SetSpawn(x, y);
                break;
            case 13 when random.Next(4) == 0:
                editor.Connection.IsReachable = random.Next(2) == 0;
                editor.Connection.Drop(random.Next(2) == 0);
                break;
            case 14:
                editor.Connection.IsReachable = true;
                break;
            case 15:
                editor.Connection.DeliverBatch();
                break;
            case 16:
                editor.Connection.DeliverEvent();
                break;
            default:
                editor.Update(0.2f);
                break;
        }
    }

    private static void ChangeObjects(Editor editor, Random random)
    {
        var objects = editor.Map.Objects;
        if (objects.Count == 0 || random.Next(3) == 0)
            editor.Map.AddObject(MapObjectTypes.Npc, random.Next(5), 0, 64, 64, new Dictionary<string, string>());
        else if (random.Next(2) == 0)
            editor.Map.DeleteObject(objects[random.Next(objects.Count)].Id);
        else
            editor.Map.UpdateObject(objects[random.Next(objects.Count)] with { X = random.Next(100), Name = random.Next(5).ToString() });
    }
}
