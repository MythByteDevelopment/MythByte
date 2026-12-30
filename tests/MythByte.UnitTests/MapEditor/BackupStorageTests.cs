using Microsoft.Xna.Framework;
using MythByte.Application.World.Backups;
using MythByte.Domain.Entities;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Server;
using MythByte.Shared.Maps;
using MythByte.Shared.World.Backups;

namespace MythByte.UnitTests.MapEditor;

public class BackupStorageTests : IDisposable
{
    private readonly EditorFixture _fixture = new();
    private readonly BackupStorage _sut;

    public BackupStorageTests()
    {
        _sut = _fixture.Backups;
        _fixture.Storage.NewMap("town", 10, 8);
        _sut.Make("first");
        _fixture.Session.Document!.SetSpawn(1, 1);
        _fixture.Sync();
        _fixture.Api.BackupRestored = RestoreOnServer;
    }

    private WorldBackupResponse Backup => _fixture.Api.Backups[0].Backup;

    public void Dispose() => _fixture.Dispose();

    private void RestoreOnServer(Guid id) =>
        _fixture.Server.World.RestoreAsync(id, () =>
        {
            var now = _fixture.Api.Documents.Single(d => d.Id == id);
            var document = new WorldDocument { Id = id, Name = now.Name, Content = now.Content, Version = now.Version };
            var stored = new WorldBackupDocument { DocumentId = id, Name = now.Name, Content = _fixture.Api.Backups[0].Documents.Single(d => d.Id == id).Content };
            var restore = WorldRestore.One(document, stored, Guid.NewGuid());
            _fixture.Api.Store(id, document.Version, document.Content);
            return Task.FromResult(restore);
        }, "mira").GetAwaiter().GetResult();

    [Fact]
    public void View_Map_ShowsTheBackupAndLeavesTheLiveMap()
    {
        var other = _fixture.Join("tom", "town");

        _sut.View(Backup, Backup.Documents[0]);
        other.Update(0.1f);

        Assert.True(_fixture.Session.IsReadOnly);
        Assert.Equal((5, 4), _fixture.Session.Document!.Map.Spawn);
        Assert.False(_fixture.Live.IsLive);
        Assert.Equal("tom", Assert.Single(other.People).Name);
    }

    [Fact]
    public void View_Map_CannotBeChanged()
    {
        _sut.View(Backup, Backup.Documents[0]);
        var session = _fixture.Session;
        _fixture.UseTile("Outdoor/grass", 0);
        var revision = session.Document!.Revision;

        session.BeginStroke(new Point(1, 1), false);
        session.Fill(Point.Zero);
        session.FillRectangle(Point.Zero, new Point(2, 2));
        session.PlaceObject(new Point(1, 1));
        session.SetSpawn(new Point(2, 2));

        Assert.Equal(revision, session.Document.Revision);
        Assert.False(session.Document.IsStroking);
        Assert.False(session.Document.Edits.HasPending);
        Assert.StartsWith("This is a backup", session.Status);
    }

    [Fact]
    public void View_ThenOpenTheMap_IsLiveAgain()
    {
        _sut.View(Backup, Backup.Documents[0]);

        _fixture.Storage.OpenMap("town");

        Assert.False(_fixture.Session.IsReadOnly);
        Assert.Equal((1, 1), _fixture.Session.Document!.Map.Spawn);
        _fixture.Session.SetSpawn(new Point(3, 3));
        _fixture.Sync();
        Assert.Equal((3, 3), ServerMapFormat.Read(_fixture.Api.Document("town").Content, "town", _fixture.Paths.Maps).Spawn);
    }

    [Fact]
    public void RestoreOne_MapIsOpen_ShowsTheRestoredMapAndKeepsEditing()
    {
        _sut.RestoreOne(Backup, Backup.Documents[0]);
        for (var i = 0; i < 5; i++)
            _fixture.Update();

        Assert.Equal((5, 4), _fixture.Session.Document!.Map.Spawn);
        Assert.True(_fixture.Live.IsLive);
        Assert.Equal("mira restored 'town' from a backup.", _fixture.Session.Status);
        _fixture.Session.SetSpawn(new Point(3, 3));
        _fixture.Sync();
        Assert.Equal((3, 3), ServerMapFormat.Read(_fixture.Api.Document("town").Content, "town", _fixture.Paths.Maps).Spawn);
    }

    [Fact]
    public void RestoreOne_LookingAtTheBackup_OpensTheLiveMap()
    {
        _sut.View(Backup, Backup.Documents[0]);

        _sut.RestoreOne(Backup, Backup.Documents[0]);

        Assert.False(_fixture.Session.IsReadOnly);
        Assert.True(_fixture.Live.IsLive);
        Assert.Equal((5, 4), _fixture.Session.Document!.Map.Spawn);
    }

    [Fact]
    public void Make_NoName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _sut.Make(" "));
    }

    [Fact]
    public void Download_Backup_SavesTheZip()
    {
        _sut.Download(Backup);

        var path = _fixture.Session.Status["Backup saved as ".Length..];
        Assert.EndsWith(".zip", path);
        Assert.Equal([1, 2, 3], File.ReadAllBytes(path));
    }

    [Fact]
    public void Reload_LookingAtABackup_KeepsShowingIt()
    {
        _sut.View(Backup, Backup.Documents[0]);

        _fixture.Storage.Reload();

        Assert.True(_fixture.Session.IsReadOnly);
        Assert.Equal((5, 4), _fixture.Session.Document!.Map.Spawn);
    }
}
