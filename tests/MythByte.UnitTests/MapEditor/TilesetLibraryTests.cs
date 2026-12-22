using MythByte.MapEditor.Content;
using MythByte.Shared.Maps;

namespace MythByte.UnitTests.MapEditor;

public class TilesetLibraryTests : IDisposable
{
    private readonly EditorFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void Refresh_ImageWithoutTileset_CreatesNamedTileset()
    {
        _fixture.WriteTilesetImage("Outdoor/Snow/snow.png", 128, 128);

        _fixture.Tilesets.Refresh();

        var snow = _fixture.Tilesets.Find(_fixture.Tilesets.PathOf("Outdoor/Snow/snow.tsj"))!;
        Assert.Equal((64, 64, 4, 2), (snow.TileWidth, snow.TileHeight, snow.TileCount, snow.Columns));
        Assert.Equal("snow_003", snow.TileNames![3]);
        Assert.Empty(_fixture.Tilesets.Problems);
    }

    [Fact]
    public void Refresh_ImageWithSizeInName_UsesThatTileSize()
    {
        _fixture.WriteTilesetImage("Outdoor/Snow/snow_128x192.png", 256, 192);

        _fixture.Tilesets.Refresh();

        var snow = _fixture.Tilesets.Find(_fixture.Tilesets.PathOf("Outdoor/Snow/snow_128x192.tsj"))!;
        Assert.Equal((128, 192, 2), (snow.TileWidth, snow.TileHeight, snow.TileCount));
    }

    [Fact]
    public void Refresh_ImageThatDoesNotDivideIntoTiles_ReportsProblem()
    {
        _fixture.WriteTilesetImage("Outdoor/odd.png", 100, 64);

        _fixture.Tilesets.Refresh();

        Assert.Contains("100 x 64", Assert.Single(_fixture.Tilesets.Problems));
        Assert.False(File.Exists(_fixture.Tilesets.PathOf("Outdoor/odd.tsj")));
    }

    [Fact]
    public void Rows_NestedFolders_GroupsTilesetsAndHidesCollapsedFolders()
    {
        var all = TilesetTree.Rows(_fixture.Tilesets.Tilesets, new HashSet<string>());
        var collapsed = TilesetTree.Rows(_fixture.Tilesets.Tilesets, new HashSet<string> { "Outdoor" });

        Assert.Equal(["Markers", "Markers/markers", "Outdoor", "Outdoor/Town", "Outdoor/Town/house", "Outdoor/grass"], all.Select(r => r.Path));
        Assert.Equal(["Markers", "Markers/markers", "Outdoor"], collapsed.Select(r => r.Path));
    }

    [Fact]
    public void MapTreeRows_MapsInFolders_ListsFoldersFirst()
    {
        var rows = MapTree.Rows(["town", "caves/mine", "caves/deep/lake"], new HashSet<string>());

        Assert.Equal(["caves", "caves/deep", "caves/deep/lake", "caves/mine", "town"], rows.Select(r => r.Path));
        Assert.Equal([0, 1, 2, 1, 0], rows.Select(r => r.Depth));
    }

    [Fact]
    public void ClientContent_EveryTileset_LoadsWithUniqueNameAndNamedTiles()
    {
        var tilesets = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Content", "Tilesets"), "*.tsj", SearchOption.AllDirectories)
            .Select(TiledMapReader.ReadTileset)
            .ToList();

        Assert.Equal(tilesets.Count, tilesets.Select(t => t.Name).Distinct().Count());
        Assert.All(tilesets, t => Assert.True(File.Exists(t.ImagePath)));
        Assert.All(tilesets, t => Assert.Equal(t.TileCount, t.TileNames!.Count));
        Assert.Contains(tilesets, t => t.Name == "markers" && t.TileNames!.Values.Order().SequenceEqual([TilesetLibrary.CollisionTile, TilesetLibrary.EncounterTile]));
    }
}
