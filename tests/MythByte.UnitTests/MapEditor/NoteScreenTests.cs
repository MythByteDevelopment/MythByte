using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Moq;
using MythByte.Client.Input;
using MythByte.Launcher.Distribution;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Input;
using MythByte.MapEditor.Rendering;
using MythByte.MapEditor.Ui;
using MythByte.MapEditor.Updates;
using MythByte.Shared.Responses;
using MythByte.Shared.World.Notes;

namespace MythByte.UnitTests.MapEditor;

public class NoteScreenTests : IDisposable
{
    private static readonly Point Size = new(1600, 900);

    private readonly EditorFixture _fixture = new();
    private readonly InputService _keyboard = new(InputMap.Default);
    private readonly MouseInput _mouse = new();
    private readonly EditorScreen _sut;

    public NoteScreenTests()
    {
        var updater = new EditorUpdater(new Mock<IReleaseClient>().Object, new EditorPackage(EditorPackage.CurrentPlatform()), new Mock<IEditorProcess>().Object, new UpdatePaths(Path.GetTempPath(), Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())), new SemanticVersion(1, 0, 0));
        _sut = new EditorScreen(_fixture.Session, _fixture.Storage, _fixture.Live, _fixture.Notes, _fixture.Work, _fixture.Tilesets, _fixture.Sprites, _fixture.Stamps, updater, _mouse, _keyboard);
        _fixture.Storage.NewMap("town", 30, 20);
        Frame(Point.Zero);
        Press(Keys.N);
    }

    private MapNoteResponse Note => Assert.Single(_fixture.Api.Notes);

    public void Dispose() => _fixture.Dispose();

    private void Frame(Point position, bool left = false, params Keys[] keys)
    {
        _keyboard.Update(new KeyboardState(keys), default);
        _mouse.Update(new MouseState(position.X, position.Y, 0, left ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released));
        _sut.Update(0.016f, Size);
    }

    private void Click(Point position)
    {
        Frame(position);
        Frame(position, left: true);
        Frame(position);
    }

    private void ClickText(string text)
    {
        var drawn = new RecordingCanvas(Size);
        _sut.Draw(drawn);
        Click(drawn.Positions[text] + new Point(4, 4));
        Frame(Point.Zero);
    }

    private void Drag(Point from, Point to)
    {
        Frame(_sut.ScreenOf(from, Size));
        Frame(_sut.ScreenOf(from, Size), left: true);
        Frame(_sut.ScreenOf(to, Size), left: true);
        Frame(_sut.ScreenOf(to, Size));
        Frame(Point.Zero);
    }

    private void Press(params Keys[] keys)
    {
        Frame(Point.Zero, false, keys);
        Frame(Point.Zero);
    }

    private void Type(string text)
    {
        foreach (var character in text)
            _keyboard.AddTypedCharacter(character);
        Frame(Point.Zero);
    }

    private void Place(Point cell, string text)
    {
        Click(_sut.ScreenOf(cell, Size));
        Click(_sut.ScreenOf(cell, Size));
        Frame(Point.Zero);
        Type(text);
        Press(Keys.Enter);
    }

    [Fact]
    public void DoubleClick_EmptyTile_PlacesNoteWithTypedText()
    {
        Place(new Point(3, 4), "Fix the well");

        Assert.Equal((3, 4, 1, 1, "Fix the well", "dev"), (Note.X, Note.Y, Note.Width, Note.Height, Note.Text, Note.Author));
        Assert.False(_sut.HasDialog);
        Assert.Contains("Fix the well", _sut.Texts);
        Assert.Contains(_sut.Texts, t => t.StartsWith("By dev, "));
        Assert.False(_fixture.Session.Document!.Edits.CanUndo);
    }

    [Fact]
    public void Click_EmptyTile_PlacesNothing()
    {
        Click(_sut.ScreenOf(new Point(3, 4), Size));

        Assert.False(_sut.HasDialog);
    }

    [Fact]
    public void Drag_OverTiles_PlacesNoteOnArea()
    {
        Drag(new Point(5, 6), new Point(2, 3));
        Type("Forest here");
        Press(Keys.Enter);

        Assert.Equal((2, 3, 4, 4), (Note.X, Note.Y, Note.Width, Note.Height));
    }

    [Fact]
    public void NewNote_EmptyText_StaysOpenAndEscapeCancels()
    {
        Drag(new Point(2, 3), new Point(3, 3));
        Press(Keys.Enter);
        Assert.Contains("Write a text first.", _sut.Texts);

        Press(Keys.Escape);

        Assert.False(_sut.HasDialog);
        Assert.Empty(_fixture.Api.Notes);
    }

    [Fact]
    public void NewNote_ServerGone_KeepsTheTypedText()
    {
        Drag(new Point(2, 3), new Point(3, 3));
        Type("Do not lose me");
        _fixture.Api.Failure = ApiMessages.ServerUnreachable;
        Press(Keys.Enter);
        Frame(Point.Zero);
        Assert.Contains("Do not lose me|", _sut.Texts);

        _fixture.Api.Failure = null;
        Press(Keys.Enter);

        Assert.Equal("Do not lose me", Note.Text);
    }

    [Fact]
    public void Drag_Pin_MovesTheNoteAndKeepsItOnTheMap()
    {
        Drag(new Point(2, 3), new Point(4, 4));
        Type("Area");
        Press(Keys.Enter);

        Drag(new Point(2, 3), new Point(5, 4));
        Assert.Equal((5, 4, 3, 2), (Note.X, Note.Y, Note.Width, Note.Height));
        Drag(new Point(5, 4), new Point(0, 0));
        _fixture.Notes.MoveSelected(-9, 99);

        Assert.Equal((0, 18), (Note.X, Note.Y));
    }

    [Fact]
    public void Enter_NewText_ChangesTheNote()
    {
        Place(new Point(3, 4), "Fix");

        Press(Keys.Enter);
        Type(" the well");
        Press(Keys.Enter);

        Assert.Equal("Fix the well", Note.Text);
    }

    [Fact]
    public void Reply_TypedAndEnter_IsShownUnderTheNote()
    {
        Place(new Point(3, 4), "Fix the well");

        ClickText("Write a reply");
        Type("Done");
        Press(Keys.Enter);

        Assert.Equal(("Done", "dev"), Assert.Single(Note.Replies) is var reply ? (reply.Text, reply.Author) : default);
        Assert.Contains("Done", _sut.Texts);
        Assert.Contains("Write a reply", _sut.Texts);
    }

    [Fact]
    public void Reply_ServerGone_KeepsTheTypedText()
    {
        Place(new Point(3, 4), "Fix the well");
        ClickText("Write a reply");
        Type("Half a story");
        _fixture.Api.Failure = ApiMessages.ServerUnreachable;

        ClickText("Reply");
        Assert.Contains("Half a story", _sut.Texts);
        _fixture.Api.Failure = null;
        ClickText("Reply");

        Assert.Equal("Half a story", Assert.Single(Note.Replies).Text);
    }

    [Fact]
    public void Resolve_Note_HidesItUntilResolvedNotesAreShown()
    {
        Place(new Point(3, 4), "Fix the well");
        ClickText("Resolve");
        Assert.Contains("Open again", _sut.Texts);

        Press(Keys.Escape);
        Assert.Empty(_fixture.Notes.OnMap);
        ClickText("Show resolved");
        Assert.Equal(Note.Id, Assert.Single(_fixture.Notes.OnMap).Id);
        ClickText("Fix the well");
        ClickText("Open again");

        Assert.Null(Note.ResolvedAt);
    }

    [Fact]
    public void Assign_Teammate_ShowsTheNameAndCanBeCleared()
    {
        Place(new Point(3, 4), "Fix the well");
        ClickText("Assign");
        ClickText("tom");
        Assert.Contains("Assigned to tom", _sut.Texts);

        ClickText("Assign");
        ClickText("(nobody)");

        Assert.Contains("Not assigned", _sut.Texts);
    }

    [Fact]
    public void Delete_AfterConfirming_RemovesTheNote()
    {
        Place(new Point(3, 4), "Fix the well");
        Press(Keys.Delete);
        Assert.Single(_fixture.Api.Notes);

        ClickText("Delete");

        Assert.Empty(_fixture.Api.Notes);
        Assert.Null(_fixture.Notes.Selected);
    }

    [Fact]
    public void ShowNotes_Off_HidesThePins()
    {
        Place(new Point(3, 4), "Fix the well");
        Press(Keys.Escape);
        ClickText("Show notes");

        Assert.Empty(_fixture.Notes.OnMap);
        Press(Keys.N);
        Assert.Single(_fixture.Notes.OnMap);
    }

    [Fact]
    public void AllMaps_ClickNote_OpensItsMapAtThatPlace()
    {
        _fixture.Notes.Place(new Rectangle(28, 18, 1, 1), "Far away", () => { });
        _fixture.Sync();
        _fixture.Storage.NewMap("cave", 5, 5);
        Press(Keys.N);
        Assert.Empty(_fixture.Notes.OnMap);

        ClickText("All maps");
        ClickText("Far away");

        Assert.Equal("town", _fixture.Session.MapName);
        Assert.Equal(Note.Id, _fixture.Notes.Selected?.Id);
        Assert.True(EditorScreen.Viewport(Size).Contains(_sut.ScreenOf(new Point(28, 18), Size)));
    }

    [Fact]
    public void AllMaps_Filters_ShowMineOpenAndResolved()
    {
        Place(new Point(1, 1), "Mine and open");
        var map = _fixture.Session.Document!.Id;
        _fixture.Api.Notes.Add(Other(map, "Theirs and open"));
        _fixture.Api.Notes.Add(Other(map, "Theirs and resolved") with { ResolvedAt = DateTime.UtcNow, ResolvedBy = "tom" });
        _fixture.Api.Notes.Add(Other(map, "Given to me") with { AssigneeId = _fixture.Api.Account!.Id, Assignee = "dev" });
        Press(Keys.B);
        ClickText("Notes");
        ClickText("Notes of all maps");
        Assert.Equal(["Given to me", "Mine and open", "Theirs and open"], Shown());

        ClickText("My notes");
        Assert.Equal(["Given to me", "Mine and open"], Shown());
        ClickText("My notes");
        ClickText("Resolved");

        Assert.Equal(["Theirs and resolved"], Shown());

        IEnumerable<string> Shown() => _sut.Texts.Where(t => t.StartsWith("Given") || t.EndsWith("open") || t.EndsWith("resolved")).Where(t => !t.StartsWith("by ")).Distinct().Order(StringComparer.Ordinal);
    }

    [Fact]
    public async Task Teammate_PlacesAndDeletes_AppearsRightAway()
    {
        var note = Other(_fixture.Session.Document!.Id, "From tom");
        await _fixture.Server.World.TellAsync(note.MapId, e => e.NoteChanged(note.MapId, note));
        Frame(Point.Zero);
        Assert.Contains("From tom", _sut.Texts);

        await _fixture.Server.World.TellAsync(note.MapId, e => e.NoteDeleted(note.MapId, note.Id));
        await _fixture.Server.World.TellAsync(note.MapId, e => e.NoteChanged(note.MapId, note));
        Frame(Point.Zero);

        Assert.DoesNotContain("From tom", _sut.Texts);
    }

    [Fact]
    public async Task Teammate_OlderVersionArrivesLate_IsIgnored()
    {
        var note = Other(_fixture.Session.Document!.Id, "New text") with { Version = 3 };
        await _fixture.Server.World.TellAsync(note.MapId, e => e.NoteChanged(note.MapId, note));
        await _fixture.Server.World.TellAsync(note.MapId, e => e.NoteChanged(note.MapId, note with { Version = 2, Text = "Old text" }));
        Frame(Point.Zero);

        Assert.Equal("New text", Assert.Single(_fixture.Notes.Listed).Text);
    }

    [Fact]
    public void Reconnect_NotesChangedMeanwhile_LoadsThemAgain()
    {
        Place(new Point(3, 4), "Gone soon");
        _fixture.Connection.IsReachable = false;
        _fixture.Connection.Drop(true);
        Frame(Point.Zero);
        _fixture.Api.Notes.Clear();
        _fixture.Api.Notes.Add(Other(_fixture.Session.Document!.Id, "Placed meanwhile"));

        _fixture.Connection.IsReachable = true;
        for (var i = 0; i < 1000 && !_fixture.Live.IsLive; i++)
            Frame(Point.Zero);

        Assert.Equal("Placed meanwhile", Assert.Single(_fixture.Notes.Listed).Text);
        Assert.Null(_fixture.Notes.Selected);
    }

    [Fact]
    public void LogOut_NotesOnTheMap_ForgetsThem()
    {
        Place(new Point(3, 4), "Secret plan");

        _fixture.Storage.LogOut();
        Frame(Point.Zero);

        Assert.Empty(_fixture.Notes.Listed);
        Assert.DoesNotContain("Secret plan", _sut.Texts);
    }

    private static MapNoteResponse Other(Guid mapId, string text) => new()
    {
        Id = Guid.NewGuid(),
        MapId = mapId,
        MapName = "town",
        X = 6,
        Y = 6,
        Width = 1,
        Height = 1,
        Text = text,
        AuthorId = Guid.NewGuid(),
        Author = "tom",
        CreatedAt = DateTime.UtcNow,
        Version = 1
    };
}
