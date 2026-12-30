using Microsoft.Xna.Framework;
using MythByte.MapEditor.Server;
using MythByte.Shared.Maps;
using MythByte.Shared.Responses;
using MythByte.Shared.World;

namespace MythByte.UnitTests.MapEditor;

public class MapStorageTests : IDisposable
{
    private readonly EditorFixture _fixture = new();
    private readonly MapStorage _sut;
    private readonly List<string> _logins = [];
    private readonly List<MapDraft> _drafts = [];
    private IReadOnlyList<OlderTileset> _older = [];

    public MapStorageTests()
    {
        _sut = _fixture.Storage;
        _sut.LoginNeeded += _logins.Add;
        _sut.DraftFound += _drafts.Add;
        _sut.OlderTilesetsFound += older => _older = older;
        _sut.NewMap("town", 10, 8);
        _fixture.UseTile("Outdoor/grass", 0);
        _fixture.Session.Fill(Point.Zero);
        _fixture.Sync();
    }

    public void Dispose() => _fixture.Dispose();

    private void LoseConnection()
    {
        _fixture.Connection.IsReachable = false;
        _fixture.Connection.Drop(true);
        _fixture.Update();
    }

    private TileMap OnServer(string name) => ServerMapFormat.Read(_fixture.Api.Document(name).Content, name, _fixture.Paths.Maps);

    [Fact]
    public void Edit_OpenMap_IsSavedWithoutSaving()
    {
        _fixture.Session.Document!.SetSpawn(1, 1);
        _fixture.Sync();

        Assert.Equal((1, 1), OnServer("town").Spawn);
        Assert.Equal(3, _fixture.Api.Document("town").Version);
    }

    [Fact]
    public void SaveCopy_MapInFolder_StoresTilesetPathsRelativeToTheMapsFolder()
    {
        _sut.SaveCopy("caves/mine");

        Assert.Equal("caves/mine", _fixture.Session.MapName);
        Assert.Contains("\"../Tilesets/Outdoor/grass.tsj\"", _fixture.Api.Document("caves/mine").Content);
        Assert.NotNull(_fixture.Session.Document!.TileAt(MapLayers.Ground, 9, 7));
        Assert.Equal(1, Assert.Single(OnServer("caves/mine").Tilesets).FirstGid);
        Assert.Equal(["caves/mine", "town"], _sut.Names);
    }

    [Fact]
    public void Edit_NoConnection_KeepsWorkOpenAndSendsItWhenConnected()
    {
        LoseConnection();
        _fixture.Session.Document!.SetSpawn(1, 1);
        _fixture.Update(3);

        Assert.True(_fixture.Session.StatusIsError);
        Assert.True(_sut.HasDraft("town"));
        Assert.Equal((5, 4), OnServer("town").Spawn);

        _fixture.Connection.IsReachable = true;
        for (var i = 0; i < 10; i++)
            _fixture.Update(3);
        _fixture.Sync();

        Assert.Equal((1, 1), OnServer("town").Spawn);
        Assert.False(_sut.HasDraft("town"));
        Assert.False(_fixture.Session.StatusIsError);
    }

    [Fact]
    public void SendDraft_AfterClosingWithoutConnection_AppliesTheKeptChanges()
    {
        LoseConnection();
        _fixture.UseTile("Outdoor/grass", 3);
        _fixture.Session.BeginStroke(new Point(2, 2), false);
        _fixture.Session.EndStroke();
        _sut.KeepPending();
        _fixture.Session.Close();
        _fixture.Live.Close();
        _fixture.Connection.IsReachable = true;

        _sut.OpenMap("town");
        _sut.SendDraft(Assert.Single(_drafts));
        _fixture.Sync();

        Assert.False(_sut.HasDraft("town"));
        Assert.Equal(3, OnServer("town").Layer(MapLayers.Ground)!.GidAt(2, 2) - 1);
        _fixture.Session.Undo();
        Assert.Equal("grass", _fixture.Session.NameOf(_fixture.Session.Document!.TileAt(MapLayers.Ground, 2, 2)!));
    }

    [Fact]
    public void DiscardDraft_AfterClosingWithoutConnection_LeavesTheMapAlone()
    {
        LoseConnection();
        _fixture.Session.Document!.SetSpawn(1, 1);
        _sut.KeepPending();
        _fixture.Live.Close();
        _fixture.Connection.IsReachable = true;

        _sut.OpenMap("town");
        _sut.DiscardDraft(Assert.Single(_drafts));

        Assert.False(_sut.HasDraft("town"));
        Assert.Equal((5, 4), _fixture.Session.Document.Map.Spawn);
    }

    [Fact]
    public void NewMap_NoConnection_SaysSoAndCreatesNothing()
    {
        _fixture.Api.Failure = ApiMessages.ServerUnreachable;

        _sut.NewMap("cave", 5, 5);

        Assert.StartsWith("Cannot reach the MythByte server.", _fixture.Session.Status);
        Assert.Equal("town", _fixture.Session.MapName);
        Assert.Equal(["town"], _sut.Names);
    }

    [Fact]
    public void Update_LoginExpired_AsksLoginAndKeepsWork()
    {
        _fixture.Connection.JoinFailure = ApiMessages.NotLoggedIn;
        _fixture.Connection.Drop(true);
        _fixture.Session.Document!.SetSpawn(1, 1);

        _fixture.Update();
        _fixture.Update();
        _fixture.Update();

        Assert.Single(_logins);
        Assert.Null(_sut.Account);
        Assert.NotNull(_fixture.Session.Document);
        Assert.True(_fixture.Drafts.Has(_fixture.Session.Document.Id));
    }

    [Fact]
    public void Rename_OpenMap_KeepsEditing()
    {
        _sut.Rename("village");
        _fixture.Session.Document!.SetSpawn(1, 1);
        _fixture.Sync();

        Assert.Equal(["village"], _sut.Names);
        Assert.Equal((1, 1), OnServer("village").Spawn);
    }

    [Fact]
    public async Task Rename_BySomeoneElse_ShowsTheNewName()
    {
        await _fixture.Server.World.RenameAsync(_fixture.Session.Document!.Id, () => Task.FromResult("village"), "mira");

        _fixture.Update();

        Assert.Equal("village", _fixture.Session.MapName);
        Assert.Equal(["village"], _sut.Names);
        Assert.Equal("mira renamed 'town' to 'village'.", _fixture.Session.Status);
    }

    [Fact]
    public void DeleteAndRestore_OpenMap_BringsItBack()
    {
        IReadOnlyList<WorldDocumentSummary> deleted = [];

        _sut.Delete();
        Assert.Null(_fixture.Session.Document);
        Assert.Empty(_sut.Names);
        _sut.ListDeleted(maps => deleted = maps);
        _sut.Restore(Assert.Single(deleted));

        Assert.Equal("town", _fixture.Session.MapName);
        Assert.Equal(["town"], _sut.Names);
    }

    [Fact]
    public async Task Delete_BySomeoneElse_ClosesTheMapAndSaysWho()
    {
        var id = _fixture.Session.Document!.Id;
        await _fixture.Server.World.DeleteAsync(id, () => _fixture.Api.DeleteAsync(WorldDocumentType.Map, id), "mira");

        _fixture.Update();

        Assert.Null(_fixture.Session.Document);
        Assert.Empty(_sut.Names);
        Assert.Equal("'town' was deleted by mira. Bring it back with File, Deleted maps.", _fixture.Session.Status);
    }

    [Fact]
    public void OpenMap_SavedWithMoreTiles_WarnsThatTilesetsAreOlder()
    {
        _fixture.AddTileset("Outdoor/grass", 6, 2, 64, 64, "grass", "path", "path_b", "water", "sand", "stone");
        _fixture.Tilesets.Refresh();

        _sut.OpenMap("town");

        Assert.Equal(new OlderTileset("grass", 6, 8), Assert.Single(_older));
        _fixture.UseTile("Outdoor/grass", 1);
        _fixture.Session.Fill(Point.Zero);
        _fixture.Sync();
        _older = [];
        _sut.OpenMap("town");
        Assert.Single(_older);
    }

    [Fact]
    public void OpenMap_TilesetsGrewSinceSave_WarnsNothing()
    {
        _fixture.AddTileset("Outdoor/grass", 10, 2, 64, 64, "grass", "path", "path_b", "water", "sand", "stone", "mud", "snow", "ice", "clay");
        _fixture.Tilesets.Refresh();

        _sut.OpenMap("town");

        Assert.Empty(_older);
    }

    [Fact]
    public void OpenMap_TilesetNotOnThisComputer_KeepsCurrentMapLiveAndSaysWhy()
    {
        _sut.NewMap("cave", 5, 5);
        File.Delete(_fixture.Tile("Outdoor/grass", 0).TilesetKey);

        _sut.OpenMap("town");

        Assert.Equal("cave", _fixture.Session.MapName);
        Assert.Contains("grass.tsj", _fixture.Session.Status);
        Assert.Contains("older than this map", _fixture.Session.Status);
        _fixture.Session.Document!.SetSpawn(0, 0);
        _fixture.Sync();
        Assert.Equal((0, 0), OnServer("cave").Spawn);
    }

    [Fact]
    public void Reload_ChangesNotSentYet_ThrowsInvalidOperationException()
    {
        LoseConnection();
        _fixture.Session.Document!.SetSpawn(1, 1);

        Assert.Throws<InvalidOperationException>(_sut.Reload);
    }

    [Fact]
    public void LogOut_OpenMap_ClosesItAndHidesTheList()
    {
        _sut.LogOut();

        Assert.Null(_fixture.Session.Document);
        Assert.Empty(_sut.Names);
        Assert.False(_sut.CanEdit);
    }
}
