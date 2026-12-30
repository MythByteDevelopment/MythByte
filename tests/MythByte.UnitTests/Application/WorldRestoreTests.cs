using MythByte.Application.World.Backups;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.UnitTests.Application;

public class WorldRestoreTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

    private static WorldDocument Document(string name, string content = "new", bool deleted = false) =>
        new() { Id = Guid.NewGuid(), Name = name, Content = content, Version = 5, DeletedAt = deleted ? Now.AddDays(-1) : null };

    private static WorldBackupDocument Stored(WorldDocument document, string name, string content = "old") =>
        new() { DocumentId = document.Id, Kind = document.Kind, Name = name, Content = content, Version = 2 };

    private static WorldRestore Everything(WorldDocument[] documents, params WorldBackupDocument[] backup)
    {
        var restore = WorldRestore.Everything(documents, backup, UserId, Now);
        restore.UseTemporaryNames();
        restore.UseNewNames();
        return restore;
    }

    [Fact]
    public void Everything_ChangedMap_GetsOldContentAndANewVersion()
    {
        var town = Document("town");

        var result = Everything([town], Stored(town, "town"));

        Assert.Equal(("old", 6, UserId), (town.Content, town.Version, town.EditorId));
        Assert.Equal([town.Id], result.Changed);
    }

    [Fact]
    public void Everything_SameMap_IsLeftAlone()
    {
        var town = Document("town", "old");

        var result = Everything([town], Stored(town, "town"));

        Assert.Equal((5, null), (town.Version, town.EditorId));
        Assert.Empty(result.Changed);
        Assert.False(result.HasNewNames);
    }

    [Fact]
    public void Everything_DeletedAndNewerMaps_AreBroughtBackAndDeleted()
    {
        var town = Document("town", deleted: true);
        var cave = Document("cave");

        var result = Everything([town, cave], Stored(town, "town"));

        Assert.Null(town.DeletedAt);
        Assert.Equal(Now, cave.DeletedAt);
        Assert.Equal([cave.Id], result.Removed);
    }

    [Fact]
    public void Everything_SwappedNames_AreSwappedBack()
    {
        var one = Document("b");
        var two = Document("a");

        Everything([one, two], Stored(one, "a"), Stored(two, "b"));

        Assert.Equal(("a", "b"), (one.Name, two.Name));
    }

    [Fact]
    public void Everything_NewerMapTookTheName_GetsAFreeName()
    {
        var old = Document("village");
        var newer = Document("town");
        var second = Document("town_2", deleted: true);

        Everything([old, newer, second], Stored(old, "town"));

        Assert.Equal(("town", "town_3", "town_2"), (old.Name, newer.Name, second.Name));
    }

    [Fact]
    public void Everything_SameNameOtherKind_KeepsItsName()
    {
        var map = Document("town");
        var quest = Document("town");
        quest.Kind = WorldDocumentKind.Quest;

        Everything([map, quest], Stored(map, "town"));

        Assert.Equal("town", quest.Name);
    }

    [Fact]
    public void One_RenamedSinceTheBackup_KeepsItsNameNow()
    {
        var town = Document("village", deleted: true);

        var result = WorldRestore.One(town, Stored(town, "town"), UserId);

        Assert.Equal(("village", "old", null), (town.Name, town.Content, town.DeletedAt));
        Assert.Equal([town.Id], result.Changed);
    }
}
