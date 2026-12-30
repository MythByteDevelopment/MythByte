using System.IO.Compression;
using MythByte.Application.World.Backups;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.UnitTests.Application;

public class WorldBackupArchiveTests
{
    private const string Map = """{"type":"map","tilesets":[{"firstgid":1,"source":"../Tilesets/grass.tsj"}]}""";

    private static Dictionary<string, string> Read(params WorldBackupDocument[] documents)
    {
        var bytes = WorldBackupArchive.Write(new WorldBackup { CreatedAt = new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc), Documents = [.. documents] });
        using var archive = new ZipArchive(new MemoryStream(bytes));
        return archive.Entries.ToDictionary(e => e.FullName, e => new StreamReader(e.Open()).ReadToEnd());
    }

    [Fact]
    public void Write_MapsQuestsAndDialogs_AreSeparateFiles()
    {
        var files = Read(
            new WorldBackupDocument { Name = "town", Content = Map },
            new WorldBackupDocument { Kind = WorldDocumentKind.Quest, Name = "town", Content = "{}" },
            new WorldBackupDocument { Kind = WorldDocumentKind.Dialog, Name = "npc/guard", Content = "{}" });

        Assert.Equal(["Maps/town.tmj", "Quests/town.json", "Dialogs/npc/guard.json"], files.Keys);
        Assert.Equal(Map, files["Maps/town.tmj"]);
    }

    [Fact]
    public void Write_MapInAFolder_PointsToTheTilesetsFromThatFolder()
    {
        var files = Read(new WorldBackupDocument { Name = "caves/deep/mine", Content = Map });

        Assert.Contains("\"../../../Tilesets/grass.tsj\"", files["Maps/caves/deep/mine.tmj"]);
    }
}
