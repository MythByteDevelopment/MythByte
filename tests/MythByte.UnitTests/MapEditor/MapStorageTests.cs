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
    private readonly List<SaveConflict> _conflicts = [];
    private readonly List<string> _logins = [];
    private IReadOnlyList<OlderTileset> _older = [];

    public MapStorageTests()
    {
        _sut = _fixture.Storage;
        _sut.ConflictFound += _conflicts.Add;
        _sut.LoginNeeded += _logins.Add;
        _sut.OlderTilesetsFound += older => _older = older;
        _sut.NewMap("town", 10, 8);
        _fixture.UseTile("Outdoor/grass", 0);
        _fixture.Session.Fill(Point.Zero);
    }

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void Save_NewThenChanged_CreatesOnceAndRaisesVersion()
    {
        _sut.Save();
        _fixture.Session.Document!.SetSpawn(1, 1);
        _sut.Save();

        Assert.Equal(("town", 2), (Assert.Single(_fixture.Api.Documents).Name, _fixture.Session.Document.Version));
        Assert.False(_fixture.Session.Document.IsDirty);
    }

    [Fact]
    public void Save_MapInFolder_StoresTilesetPathsRelativeToTheMapsFolder()
    {
        _sut.SaveCopy("caves/mine");

        Assert.Contains("\"../Tilesets/Outdoor/grass.tsj\"", _fixture.Api.Document("caves/mine").Content);
        _sut.OpenMap("caves/mine");
        Assert.NotNull(_fixture.Session.Document!.TileAt(MapLayers.Ground, 9, 7));
    }

    [Fact]
    public void Save_NoConnection_KeepsWorkOpenAndOnThisComputer()
    {
        _sut.Save();
        _fixture.Session.Document!.SetSpawn(1, 1);
        _fixture.Api.Failure = ApiMessages.ServerUnreachable;

        _sut.Save();

        Assert.True(_fixture.Session.Document.IsDirty);
        Assert.True(_fixture.Session.StatusIsError);
        Assert.StartsWith("Cannot reach the MythByte server.", _fixture.Session.Status);
        Assert.True(_sut.HasDraft("town"));
    }

    [Fact]
    public void OpenDraft_AfterFailedSave_RestoresWorkAndSavesIt()
    {
        _sut.Save();
        _fixture.Session.Document!.SetSpawn(1, 1);
        _fixture.Api.Failure = ApiMessages.ServerUnreachable;
        _sut.Save();
        _fixture.Session.Close();
        _fixture.Api.Failure = null;

        _sut.OpenDraft("town");

        Assert.Equal((1, 1), _fixture.Session.Document!.Map.Spawn);
        Assert.True(_fixture.Session.Document.IsDirty);
        _sut.Save();
        Assert.Equal(2, _fixture.Api.Document("town").Version);
        Assert.False(_sut.HasDraft("town"));
    }

    [Fact]
    public void Save_NewMapWithoutConnection_ListsItUntilItIsOnTheServer()
    {
        _fixture.Api.Failure = ApiMessages.ServerUnreachable;

        _sut.Save();

        Assert.Equal(["town"], _sut.Names);
        Assert.False(_sut.IsOnServer("town"));
        Assert.Throws<ArgumentException>(() => _sut.NewMap("town", 5, 5));
        _fixture.Api.Failure = null;
        _sut.Save();
        Assert.True(_sut.IsOnServer("town"));
    }

    [Fact]
    public void OpenServerVersion_WithDraft_DiscardsTheDraft()
    {
        _sut.Save();
        _fixture.Session.Document!.SetSpawn(1, 1);
        _fixture.Api.Failure = ApiMessages.ServerUnreachable;
        _sut.Save();

        _sut.OpenServerVersion("town");
        Assert.True(_sut.HasDraft("town"));
        _fixture.Api.Failure = null;
        _sut.OpenServerVersion("town");

        Assert.False(_sut.HasDraft("town"));
        Assert.Equal((5, 4), _fixture.Session.Document.Map.Spawn);
    }

    [Fact]
    public void Save_LoginExpired_AsksLoginAndKeepsWork()
    {
        _fixture.Api.Failure = ApiMessages.NotLoggedIn;

        _sut.Save();

        Assert.Single(_logins);
        Assert.Null(_sut.Account);
        Assert.NotNull(_fixture.Session.Document);
        Assert.True(_sut.HasDraft("town"));
    }

    [Fact]
    public void Save_SomeoneElseSavedFirst_ReportsConflictAndOverwritesNothing()
    {
        _sut.Save();
        _fixture.Api.SaveAsSomeoneElse("town");
        _fixture.Session.Document!.SetSpawn(1, 1);

        _sut.Save();

        Assert.True(Assert.Single(_conflicts).CanLoadServerVersion);
        Assert.Equal("mira", _fixture.Api.Document("town").UpdatedBy);
        Assert.True(_fixture.Session.Document.IsDirty);
    }

    [Fact]
    public void SaveCopy_AfterConflict_LeavesBothVersions()
    {
        _sut.Save();
        _fixture.Api.SaveAsSomeoneElse("town");
        _fixture.Session.Document!.SetSpawn(1, 1);
        _sut.Save();

        _sut.SaveCopy("town_copy");

        Assert.Equal(["town", "town_copy"], _sut.Names);
        Assert.Equal("town_copy", _fixture.Session.MapName);
        Assert.Equal("mira", _fixture.Api.Document("town").UpdatedBy);
    }

    [Fact]
    public void LoadServerVersion_AfterConflict_ShowsTheirMap()
    {
        _sut.Save();
        _fixture.Api.SaveAsSomeoneElse("town");
        _fixture.Session.Document!.SetSpawn(1, 1);
        _sut.Save();

        _sut.LoadServerVersion();

        Assert.Equal((5, 4), _fixture.Session.Document!.Map.Spawn);
        Assert.Equal(2, _fixture.Session.Document.Version);
        Assert.False(_fixture.Session.Document.IsDirty);
    }

    [Fact]
    public async Task Save_MapDeletedInTheMeantime_OffersOnlyACopy()
    {
        _sut.Save();
        await _fixture.Api.DeleteAsync(WorldDocumentType.Map, _fixture.Session.Document!.Id!.Value);

        _sut.Save();

        Assert.False(Assert.Single(_conflicts).CanLoadServerVersion);
        Assert.NotNull(_fixture.Session.Document);
    }

    [Fact]
    public void Save_NameTakenOnServer_ReportsAndKeepsNoDraft()
    {
        _sut.Save();
        _sut.NewMap("cave", 5, 5);
        _fixture.Api.Failure = WorldDocumentMessages.NameTaken("cave");

        _sut.Save();

        Assert.Equal("'cave' already exists.", _fixture.Session.Status);
        Assert.False(_sut.HasDraft("cave"));
    }

    [Fact]
    public void Rename_SavedMap_KeepsVersionSoTheNextSaveWorks()
    {
        _sut.Save();

        _sut.Rename("village");
        _fixture.Session.Document!.SetSpawn(1, 1);
        _sut.Save();

        Assert.Equal(["village"], _sut.Names);
        Assert.Equal(2, _fixture.Api.Document("village").Version);
    }

    [Fact]
    public void DeleteAndRestore_SavedMap_BringsItBack()
    {
        _sut.Save();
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
    public void OpenMap_SavedWithMoreTiles_WarnsThatTilesetsAreOlder()
    {
        _fixture.UseTile("Outdoor/grass", 7);
        _fixture.Session.Fill(Point.Zero);
        _sut.Save();
        _fixture.AddTileset("Outdoor/grass", 6, 2, 64, 64, "grass", "path", "path_b", "water", "sand", "stone");
        _fixture.Tilesets.Refresh();

        _sut.OpenMap("town");

        Assert.Equal(new OlderTileset("grass", 6, 8), Assert.Single(_older));
        _sut.Save();
        _older = [];
        _sut.OpenMap("town");
        Assert.Single(_older);
    }

    [Fact]
    public void OpenMap_TilesetsGrewSinceSave_WarnsNothing()
    {
        _sut.Save();
        _fixture.AddTileset("Outdoor/grass", 10, 2, 64, 64, "grass", "path", "path_b", "water", "sand", "stone", "mud", "snow", "ice", "clay");
        _fixture.Tilesets.Refresh();

        _sut.OpenMap("town");

        Assert.Empty(_older);
    }

    [Fact]
    public void OpenMap_TilesetNotOnThisComputer_KeepsCurrentMapAndSaysWhy()
    {
        _sut.Save();
        File.Delete(_fixture.Tile("Outdoor/grass", 0).TilesetKey);
        _sut.NewMap("cave", 5, 5);

        _sut.OpenMap("town");

        Assert.Equal("cave", _fixture.Session.MapName);
        Assert.Contains("grass.tsj", _fixture.Session.Status);
        Assert.Contains("older than this map", _fixture.Session.Status);
    }

    [Fact]
    public void LogOut_OpenMap_ClosesItAndHidesTheList()
    {
        _sut.Save();

        _sut.LogOut();

        Assert.Null(_fixture.Session.Document);
        Assert.Empty(_sut.Names);
        Assert.False(_sut.CanEdit);
    }
}
