using MythByte.MapEditor.Content;

namespace MythByte.UnitTests.MapEditor;

public class StampLibraryTests : IDisposable
{
    private readonly EditorFixture _fixture = new();
    private readonly DirectoryInfo _own = Directory.CreateTempSubdirectory("mythbyte-tests-");

    public void Dispose()
    {
        _fixture.Dispose();
        _own.Delete(true);
    }

    [Fact]
    public void For_DownloadedEditor_ShowsIncludedAndOwnStamps()
    {
        _fixture.Stamps.Save(new Stamp("fence", 1, 1, [new StampCell(0, 0, _fixture.Tile("Outdoor/grass", 0))]));
        var tileset = _fixture.Tilesets.Find(_fixture.Tile("Outdoor/grass", 0).TilesetKey)!;
        var sut = new StampLibrary(_fixture.Paths.With(_own.FullName, _fixture.Paths.Stamps), _fixture.Tilesets);

        sut.Save(new Stamp("bench", 1, 1, [new StampCell(0, 0, _fixture.Tile("Outdoor/grass", 1))]));

        Assert.Equal(["bench", "fence"], sut.For(tileset).Select(s => s.Name));
        Assert.Throws<InvalidOperationException>(() => sut.Delete(tileset, "fence"));
        sut.Delete(tileset, "bench");
        Assert.Equal(["fence"], sut.For(tileset).Select(s => s.Name));
    }
}
