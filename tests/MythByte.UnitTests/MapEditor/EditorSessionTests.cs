using Microsoft.Xna.Framework;
using MythByte.MapEditor.Editing;
using MythByte.Shared.Maps;

namespace MythByte.UnitTests.MapEditor;

public class EditorSessionTests : IDisposable
{
    private readonly EditorFixture _fixture = new();
    private readonly EditorSession _sut;

    public EditorSessionTests()
    {
        _sut = _fixture.Session;
        _fixture.Storage.NewMap("town", 10, 8);
    }

    public void Dispose() => _fixture.Dispose();

    private void Stroke(Point from, Point to, bool erase = false)
    {
        _sut.BeginStroke(from, erase);
        _sut.ContinueStroke(to);
        _sut.EndStroke();
    }

    private string? NameAt(string layer, int x, int y) => _sut.Document!.TileAt(layer, x, y) is { } tile ? _sut.NameOf(tile) : null;

    [Fact]
    public void NewMap_ValidName_CreatesUnsavedMapWithAllLayers()
    {
        var map = _sut.Document!.Map;

        Assert.Equal((10, 8), (map.Width, map.Height));
        Assert.All(EditorSession.PaintLayers, l => Assert.NotNull(map.Layer(l)));
        Assert.True(_sut.Document.IsDirty);
        Assert.Empty(_fixture.Storage.Names);
    }

    [Theory]
    [InlineData("Town", 10, 10)]
    [InlineData("../town", 10, 10)]
    [InlineData("", 10, 10)]
    [InlineData("a b", 10, 10)]
    [InlineData("cave", 0, 10)]
    [InlineData("cave", 10, 501)]
    public void NewMap_InvalidInput_ThrowsArgumentException(string name, int width, int height)
    {
        Assert.Throws<ArgumentException>(() => _fixture.Storage.NewMap(name, width, height));
    }

    [Fact]
    public void NewMap_ExistingName_ThrowsArgumentException()
    {
        _fixture.Storage.Save();

        Assert.Throws<ArgumentException>(() => _fixture.Storage.NewMap("town", 5, 5));
    }

    [Fact]
    public void Stroke_FirstTileOfTileset_AddsTilesetAndPaintsLine()
    {
        _fixture.UseTile("Outdoor/grass", 1);

        Stroke(new Point(1, 1), new Point(4, 1));

        Assert.Equal("grass", Assert.Single(_sut.Document!.Map.Tilesets).Name);
        Assert.All(Enumerable.Range(1, 4), x => Assert.Equal("path", NameAt(MapLayers.Ground, x, 1)));
        Assert.Null(NameAt(MapLayers.Ground, 5, 1));
    }

    [Fact]
    public void Undo_Stroke_RemovesTilesAndTilesetAndRedoRestoresThem()
    {
        _fixture.UseTile("Outdoor/grass", 1);
        Stroke(new Point(1, 1), new Point(4, 1));

        _sut.Document!.Undo();

        Assert.Null(NameAt(MapLayers.Ground, 1, 1));
        Assert.Empty(_sut.Document.Map.Tilesets);

        _sut.Document.Redo();

        Assert.Equal("path", NameAt(MapLayers.Ground, 4, 1));
        Assert.Single(_sut.Document.Map.Tilesets);
    }

    [Fact]
    public void Stroke_Erase_ClearsOnlyActiveLayer()
    {
        _fixture.UseTile("Outdoor/grass", 0);
        Stroke(new Point(0, 0), new Point(2, 0));
        _sut.SelectLayer(MapLayers.Decoration);
        Stroke(new Point(0, 0), new Point(2, 0));

        Stroke(new Point(0, 0), new Point(1, 0), erase: true);

        Assert.Null(NameAt(MapLayers.Decoration, 0, 0));
        Assert.Equal("grass", NameAt(MapLayers.Decoration, 2, 0));
        Assert.Equal("grass", NameAt(MapLayers.Ground, 0, 0));
    }

    [Fact]
    public void Stroke_OutsideMap_ChangesNothing()
    {
        _fixture.UseTile("Outdoor/grass", 0);

        Stroke(new Point(-3, -3), new Point(-1, -3));

        Assert.False(_sut.Document!.History.CanUndo);
        Assert.Empty(_sut.Document.Map.Tilesets);
    }

    [Fact]
    public void Stroke_MultiTileStamp_RepeatsWithoutOverlap()
    {
        var grass = _fixture.Tilesets.Find(_fixture.Tile("Outdoor/grass", 0).TilesetKey)!;
        _sut.Brush = StampFactory.FromPalette(grass, new Point(1, 1), new Point(0, 0));

        Stroke(new Point(2, 2), new Point(5, 2));

        Assert.Equal(new[] { "grass", "path", "grass", "path" }, Enumerable.Range(2, 4).Select(x => NameAt(MapLayers.Ground, x, 2)));
        Assert.Equal(new[] { "path_b", "water", "path_b", "water" }, Enumerable.Range(2, 4).Select(x => NameAt(MapLayers.Ground, x, 3)));
    }

    [Fact]
    public void Stroke_BigTile_PlacesItInBottomLeftCellOfItsArea()
    {
        var house = _fixture.Tilesets.Find(_fixture.Tile("Outdoor/Town/house", 0).TilesetKey)!;
        _sut.Brush = StampFactory.FromPalette(house, new Point(1, 0), new Point(1, 0));

        Stroke(new Point(3, 2), new Point(3, 2));

        Assert.Equal((2, 3), (_sut.Brush.Width, _sut.Brush.Height));
        Assert.Equal("house_blue", NameAt(MapLayers.Ground, 3, 4));
    }

    [Fact]
    public void Stroke_CollisionLayer_BlocksTilesWithMarker()
    {
        _sut.SelectLayer(MapLayers.Collision);

        Stroke(new Point(1, 0), new Point(1, 2));

        Assert.True(_sut.Document!.Map.IsBlocked(1, 1));
        Assert.False(_sut.Document.Map.IsBlocked(2, 1));
        Assert.Equal("collision", NameAt(MapLayers.Collision, 1, 1));
    }

    [Fact]
    public void Stroke_SecondTilesetWithSameName_ThrowsAndLeavesNoOpenStroke()
    {
        _fixture.AddTileset("Outdoor/Snow/grass", 2, 2, 64, 64, "snow_a", "snow_b");
        _fixture.Tilesets.Refresh();
        _fixture.UseTile("Outdoor/grass", 0);
        Stroke(new Point(0, 0), new Point(0, 0));
        _fixture.UseTile("Outdoor/Snow/grass", 0);

        Assert.Throws<InvalidOperationException>(() => _sut.BeginStroke(new Point(1, 0), false));

        Assert.False(_sut.Document!.IsStroking);
        Assert.Single(_sut.Document.Map.Tilesets);
    }

    [Fact]
    public void Fill_EnclosedArea_StopsAtOtherTiles()
    {
        _fixture.UseTile("Outdoor/grass", 3);
        Stroke(new Point(4, 0), new Point(4, 7));
        _fixture.UseTile("Outdoor/grass", 0);

        _sut.Fill(new Point(0, 0));

        Assert.Equal("grass", NameAt(MapLayers.Ground, 3, 7));
        Assert.Equal("water", NameAt(MapLayers.Ground, 4, 3));
        Assert.Null(NameAt(MapLayers.Ground, 5, 0));
    }

    [Fact]
    public void Pick_EmptyActiveLayer_PicksVisibleTileBelow()
    {
        _fixture.UseTile("Outdoor/grass", 4);
        Stroke(new Point(2, 2), new Point(2, 2));
        _sut.SelectLayer(MapLayers.Decoration);
        _sut.Brush = null;
        _sut.Tool = EditorTool.Pick;

        _sut.Pick(new Point(2, 2));

        Assert.Equal(MapLayers.Ground, _sut.ActiveLayer);
        Assert.Equal(EditorTool.Paint, _sut.Tool);
        Assert.Equal(_fixture.Tile("Outdoor/grass", 4), Assert.Single(_sut.Brush!.Cells).Tile);
    }

    [Fact]
    public void SaveStamp_FromMapSelection_CanBeReusedAfterTilesetReorder()
    {
        _fixture.UseTile("Outdoor/grass", 1);
        Stroke(new Point(0, 0), new Point(1, 0));
        _sut.SelectStamp(new Point(0, 0), new Point(2, 1));
        _sut.SaveStamp("fence");
        _fixture.AddTileset("Outdoor/grass", 8, 2, 64, 64, "path", "grass", "path_b", "water", "sand", "stone", "mud", "snow");
        _fixture.Tilesets.Refresh();

        var stamp = Assert.Single(_fixture.Stamps.For(_fixture.Tilesets.Find(_fixture.Tile("Outdoor/grass", 0).TilesetKey)!));

        Assert.Equal(("fence", 3, 2), (stamp.Name, stamp.Width, stamp.Height));
        Assert.All(stamp.Cells, c => Assert.Equal(0, c.Tile.TileId));
    }

    [Fact]
    public void PlaceObject_Door_HasTargetPropertiesAndSurvivesSave()
    {
        _sut.ObjectType = MapObjectTypes.Door;
        _sut.PlaceObject(new Point(3, 4));
        _sut.UpdateSelectedObject(o => o with { Name = "Inn", Properties = new Dictionary<string, string>(o.Properties) { ["targetMap"] = "inn", ["targetX"] = "5" } });
        _sut.MoveSelectedObject(1, -1);

        _fixture.Storage.Save();
        _fixture.Storage.OpenMap("town");

        var door = Assert.Single(_sut.Document!.Objects);
        Assert.Equal((MapObjectTypes.Door, "Inn", 256d, 192d), (door.Type, door.Name, door.X, door.Y));
        Assert.Equal(("inn", "5", "0"), (door.Properties["targetMap"], door.Properties["targetX"], door.Properties["targetY"]));
    }

    [Fact]
    public void PlaceObject_Sprite_UsesImageSize()
    {
        _fixture.WriteSprite("props/barrel.png", 64, 96);
        _sut.ObjectType = MapObjectTypes.Sprite;
        _sut.ObjectSprite = "props/barrel.png";

        _sut.PlaceObject(new Point(1, 1));

        Assert.Equal(("props/barrel.png", 64d, 96d), (_sut.SelectedObject!.Sprite, _sut.SelectedObject.Width, _sut.SelectedObject.Height));
    }

    [Fact]
    public void PlaceObject_SpriteNotChosen_ThrowsInvalidOperationException()
    {
        _sut.ObjectType = MapObjectTypes.Sprite;

        Assert.Throws<InvalidOperationException>(() => _sut.PlaceObject(new Point(1, 1)));
    }

    [Fact]
    public void Undo_EveryObjectEdit_StepsBackOneByOne()
    {
        _sut.PlaceObject(new Point(1, 1));
        _sut.MoveSelectedObject(2, 0);
        _sut.DeleteSelectedObject();

        _sut.Document!.Undo();
        Assert.Equal(192, Assert.Single(_sut.Document.Objects).X);
        _sut.Document.Undo();
        Assert.Equal(64, Assert.Single(_sut.Document.Objects).X);
        _sut.Document.Undo();
        Assert.Empty(_sut.Document.Objects);
    }

    [Fact]
    public void SetSpawn_InsideMap_CanBeUndone()
    {
        _sut.Document!.SetSpawn(1, 2);
        _sut.Document.SetSpawn(99, 2);

        Assert.Equal((1, 2), _sut.Document.Map.Spawn);
        _sut.Document.Undo();
        Assert.Equal((5, 4), _sut.Document.Map.Spawn);
    }

    [Fact]
    public void Save_ThenUndoAndRedo_TracksUnsavedChanges()
    {
        _fixture.UseTile("Outdoor/grass", 0);
        Stroke(new Point(0, 0), new Point(0, 0));
        _fixture.Storage.Save();
        Assert.False(_sut.Document!.IsDirty);

        _sut.Document.Undo();
        Assert.True(_sut.Document.IsDirty);

        _sut.Document.Redo();
        Assert.False(_sut.Document.IsDirty);
    }

    [Fact]
    public void Save_PaintedMap_OpensInGameReader()
    {
        _fixture.UseTile("Outdoor/grass", 0);
        _sut.Fill(new Point(0, 0));
        _sut.SelectLayer(MapLayers.Encounter);
        Stroke(new Point(2, 2), new Point(3, 2));

        _fixture.Storage.Save();

        var map = ServerMapFormat.Read(_fixture.Api.Document("town").Content, "town", _fixture.Paths.Maps);
        Assert.True(map.IsEncounterTile(3, 2));
        Assert.Equal((5, 4), map.Spawn);
        Assert.Equal(["town"], _fixture.Storage.Names);
    }

    [Fact]
    public void Refresh_RenamedTile_ListsMissingTilesUntilPaintedOver()
    {
        _fixture.UseTile("Outdoor/grass", 0);
        Stroke(new Point(2, 3), new Point(2, 3));
        _fixture.Storage.Save();
        _fixture.AddTileset("Outdoor/grass", 8, 2, 64, 64, "meadow", "path", "path_b", "water", "sand", "stone", "mud", "snow");

        _fixture.Storage.Reload();

        Assert.Equal(new MissingTile("grass", "grass", MapLayers.Ground, 2, 3), Assert.Single(_sut.Document!.MissingTiles));
        _fixture.UseTile("Outdoor/grass", 1);
        Stroke(new Point(2, 3), new Point(2, 3));
        Assert.Empty(_sut.Document.MissingTiles);
    }

    [Fact]
    public void Refresh_UnsavedChanges_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(_fixture.Storage.Reload);
    }
}
