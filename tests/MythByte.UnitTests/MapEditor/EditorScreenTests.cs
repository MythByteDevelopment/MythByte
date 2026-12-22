using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Input;
using MythByte.MapEditor.Ui;
using MythByte.Shared.Maps;

namespace MythByte.UnitTests.MapEditor;

public class EditorScreenTests : IDisposable
{
    private static readonly Point Size = new(1600, 900);

    private readonly EditorFixture _fixture = new();
    private readonly InputService _keyboard = new(InputMap.Default);
    private readonly MouseInput _mouse = new();
    private readonly EditorScreen _sut;
    private int _exits;

    public EditorScreenTests()
    {
        _sut = new EditorScreen(_fixture.Session, _fixture.Maps, _fixture.Tilesets, _fixture.Sprites, _fixture.Stamps, _mouse, _keyboard);
        _sut.ExitConfirmed += () => _exits++;
        Frame(Point.Zero);
    }

    public void Dispose() => _fixture.Dispose();

    private void Frame(Point position, bool left = false, bool right = false, params Keys[] keys)
    {
        _keyboard.Update(new KeyboardState(keys), default);
        _mouse.Update(new MouseState(position.X, position.Y, 0, left ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released, right ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released, ButtonState.Released));
        _sut.Update(0.016f, Size);
    }

    private void Click(Point position)
    {
        Frame(position);
        Frame(position, left: true);
        Frame(position);
    }

    private void Press(params Keys[] keys)
    {
        Frame(Point.Zero, false, false, keys);
        Frame(Point.Zero);
    }

    private void Type(string text)
    {
        foreach (var character in text)
            _keyboard.AddTypedCharacter(character);
        Frame(Point.Zero);
    }

    private void CreateMap()
    {
        _fixture.Session.NewMap("town", 10, 8);
        Frame(Point.Zero);
    }

    [Fact]
    public void NewDialog_NameTypedAndEnter_CreatesMap()
    {
        Press(Keys.LeftControl, Keys.N);
        Type("caves/mine");
        Press(Keys.Enter);

        Assert.False(_sut.HasDialog);
        Assert.Equal("caves/mine", _fixture.Session.MapName);
        Assert.Equal((48, 32), (_fixture.Session.Document!.Map.Width, _fixture.Session.Document.Map.Height));
    }

    [Fact]
    public void NewDialog_InvalidName_StaysOpen()
    {
        Press(Keys.LeftControl, Keys.N);
        Type("My Map");
        Press(Keys.Enter);

        Assert.True(_sut.HasDialog);
        Assert.Null(_fixture.Session.Document);
    }

    [Fact]
    public void MouseDrag_PaintTool_PaintsTilesUnderCursor()
    {
        CreateMap();
        _fixture.UseTile("Outdoor/grass", 0);
        var from = _sut.ScreenOf(new Point(3, 3), Size);
        var to = _sut.ScreenOf(new Point(6, 3), Size);

        Frame(from);
        Frame(from, left: true);
        Frame(to, left: true);
        Frame(to);

        Assert.All(Enumerable.Range(3, 4), x => Assert.NotNull(_fixture.Session.Document!.TileAt(MapLayers.Ground, x, 3)));
        Press(Keys.LeftControl, Keys.Z);
        Assert.Null(_fixture.Session.Document!.TileAt(MapLayers.Ground, 3, 3));
    }

    [Fact]
    public void RightDrag_PaintTool_PicksAreaAsBrush()
    {
        CreateMap();
        _fixture.UseTile("Outdoor/grass", 0);
        _fixture.Session.Fill(Point.Zero);
        _fixture.Session.Brush = null;
        var from = _sut.ScreenOf(new Point(4, 4), Size);
        var to = _sut.ScreenOf(new Point(5, 6), Size);

        Frame(from, right: true);
        Frame(to, right: true);
        Frame(to);

        Assert.Equal((2, 3), (_fixture.Session.Brush!.Width, _fixture.Session.Brush.Height));
        Assert.Equal(EditorTool.Paint, _fixture.Session.Tool);
    }

    [Fact]
    public void MouseDrag_RectangleTool_FillsAreaInOneUndoStep()
    {
        CreateMap();
        _fixture.UseTile("Outdoor/grass", 0);
        _fixture.Session.Tool = EditorTool.Rectangle;
        var from = _sut.ScreenOf(new Point(5, 5), Size);
        var to = _sut.ScreenOf(new Point(3, 4), Size);

        Frame(from, left: true);
        Frame(to, left: true);
        Frame(to);

        var document = _fixture.Session.Document!;
        Assert.Equal(6, Enumerable.Range(0, 80).Count(i => document.TileAt(MapLayers.Ground, i % 10, i / 10) is not null));
        document.Undo();
        Assert.Null(document.TileAt(MapLayers.Ground, 4, 4));
    }

    [Fact]
    public void DoubleClick_ObjectTool_PlacesObjectAndOpensItsDialog()
    {
        CreateMap();
        _fixture.Session.Tool = EditorTool.Objects;
        var cell = _sut.ScreenOf(new Point(3, 3), Size);

        Click(cell);
        Assert.Empty(_fixture.Session.Document!.Objects);
        Click(cell);

        Assert.Single(_fixture.Session.Document.Objects);
        Assert.True(_sut.HasDialog);
        Press(Keys.Enter);
        Assert.False(_sut.HasDialog);
    }

    [Fact]
    public void MouseDrag_ObjectTool_MovesObjectInOneUndoStep()
    {
        CreateMap();
        _fixture.Session.Tool = EditorTool.Objects;
        _fixture.Session.PlaceObject(new Point(3, 3));
        var from = _sut.ScreenOf(new Point(3, 3), Size);
        var to = _sut.ScreenOf(new Point(5, 4), Size);

        Frame(from, left: true);
        Frame(to, left: true);
        Frame(to);

        var moved = Assert.Single(_fixture.Session.Document!.Objects);
        Assert.Equal((320d, 256d), (moved.X, moved.Y));
        _fixture.Session.Document.Undo();
        Assert.Equal(192, Assert.Single(_fixture.Session.Document.Objects).X);
    }

    [Fact]
    public void MapList_ClickOtherMap_OpensIt()
    {
        CreateMap();
        Press(Keys.LeftControl, Keys.S);
        _fixture.Session.NewMap("cave", 5, 5);
        _fixture.Session.Save();
        _sut.LoadContent();
        Frame(Point.Zero);

        Click(new Point(100, EditorScreen.PaletteArea(Size).Bottom + 70));

        Assert.Equal("town", _fixture.Session.MapName);
    }

    [Fact]
    public void Menu_FileNew_OpensNewMapDialog()
    {
        Click(new Point(20, 10));
        Assert.Contains("Reload content", _sut.Texts);

        Click(new Point(60, 45));
        Frame(Point.Zero);

        Assert.True(_sut.HasDialog);
        Assert.Contains("New map", _sut.Texts);
    }

    [Fact]
    public void RequestExit_UnsavedChanges_AsksFirst()
    {
        CreateMap();

        _sut.RequestExit();
        Frame(Point.Zero);

        Assert.True(_sut.HasDialog);
        Assert.Equal(0, _exits);
        Assert.Contains("Unsaved changes", _sut.Texts);
        Press(Keys.Escape);
        Assert.False(_sut.HasDialog);
        Assert.Equal(0, _exits);
    }

    [Fact]
    public void RequestExit_SavedMap_ExitsAtOnce()
    {
        CreateMap();
        Press(Keys.LeftControl, Keys.S);

        _sut.RequestExit();

        Assert.Equal(1, _exits);
        Assert.True(File.Exists(_fixture.Maps.PathOf("town")));
    }

    [Fact]
    public void Update_OpenMap_ShowsPaletteTileNames()
    {
        CreateMap();

        Assert.Contains("collision", _sut.Texts);
        Assert.Contains("encounter", _sut.Texts);
    }
}
