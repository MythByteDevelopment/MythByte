using Moq;
using MythByte.Application.World.Live;
using MythByte.Application.World.Notes;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;
using MythByte.Shared.World.Notes;
using MythByte.UnitTests.DiscordBot;

namespace MythByte.UnitTests.Application;

public class MapNoteServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IMapNoteRepository> _notes = new();
    private readonly Mock<IWorldDocumentRepository> _documents = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ILiveWorld> _live = new();
    private readonly Mock<ILiveEditor> _editor = new();
    private readonly ManualTimeProvider _time = new();
    private readonly MapNote _note = new() { Id = Guid.NewGuid(), MapId = Guid.NewGuid(), Text = "Fix the well", Version = 3 };
    private readonly MapNoteService _sut;

    public MapNoteServiceTests()
    {
        _sut = new MapNoteService(_notes.Object, _documents.Object, _users.Object, _live.Object, _time);
        _notes.Setup(n => n.FindAsync(_note.Id)).ReturnsAsync(_note);
        _notes.Setup(n => n.TrySaveAsync()).ReturnsAsync(true);
        _notes.Setup(n => n.GetInfoAsync(It.IsAny<Guid>())).ReturnsAsync((Guid id) => new MapNoteInfo(id, _note.MapId, "town", _note.X, _note.Y, _note.Width, _note.Height, _note.Text, UserId, "mira", default, _note.AssigneeId, null, _note.ResolvedAt, null, _note.Version, []));
        _live.Setup(l => l.TellAsync(It.IsAny<Guid>(), It.IsAny<Func<ILiveEditor, Task>>())).Returns((Guid _, Func<ILiveEditor, Task> message) => message(_editor.Object));
    }

    [Fact]
    public async Task CreateAsync_Valid_StoresTrimmedTextAndTellsTheOthers()
    {
        _documents.Setup(d => d.ExistsAsync(WorldDocumentKind.Map, _note.MapId)).ReturnsAsync(true);

        await _sut.CreateAsync(UserId, new CreateMapNoteRequest { MapId = _note.MapId, Area = new MapNoteArea { X = 1, Y = 2, Width = 3, Height = 4 }, Text = " Fix " });

        _notes.Verify(n => n.AddAsync(It.Is<MapNote>(m => m.Text == "Fix" && m.AuthorId == UserId && m.X == 1 && m.Y == 2 && m.Width == 3 && m.Height == 4)), Times.Once);
        _editor.Verify(e => e.NoteChanged(_note.MapId, It.IsAny<MapNoteResponse>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_UnknownMap_ThrowsNotFound()
    {
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(UserId, new CreateMapNoteRequest { MapId = Guid.NewGuid(), Text = "Fix" }));

        Assert.Equal(WorldDocumentMessages.NotFound, TextErrors.TextOf(exception));
        _notes.Verify(n => n.AddAsync(It.IsAny<MapNote>()), Times.Never);
    }

    [Fact]
    public async Task EditAsync_ChangedAtTheSameMoment_TriesAgain()
    {
        _notes.SetupSequence(n => n.TrySaveAsync()).ReturnsAsync(false).ReturnsAsync(true);

        var result = await _sut.EditAsync(_note.Id, new MapNoteTextRequest { Text = "New" });

        Assert.Equal("New", result.Text);
        _notes.Verify(n => n.FindAsync(_note.Id), Times.Exactly(2));
        _editor.Verify(e => e.NoteChanged(_note.MapId, It.IsAny<MapNoteResponse>()), Times.Once);
    }

    [Fact]
    public async Task EditAsync_KeepsChanging_ThrowsConflict()
    {
        _notes.Setup(n => n.TrySaveAsync()).ReturnsAsync(false);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.EditAsync(_note.Id, new MapNoteTextRequest { Text = "New" }));
    }

    [Fact]
    public async Task EditAsync_UnknownNote_ThrowsNotFound()
    {
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.EditAsync(Guid.NewGuid(), new MapNoteTextRequest { Text = "New" }));

        Assert.Equal(MapNoteMessages.NotFound, TextErrors.TextOf(exception));
    }

    [Theory]
    [InlineData(UserRole.Player, false)]
    [InlineData(UserRole.Moderator, false)]
    [InlineData(UserRole.Developer, true)]
    [InlineData(UserRole.Admin, true)]
    public async Task AssignAsync_PerRole_AllowsOnlyTheTeam(UserRole role, bool allowed)
    {
        var user = new User { Id = Guid.NewGuid(), Username = "tom", Email = "tom@example.com", HashedPassword = "x", Role = role };
        _users.Setup(u => u.GetByIdAsync(user.Id)).ReturnsAsync(user);

        var exception = await Record.ExceptionAsync(() => _sut.AssignAsync(_note.Id, new AssignMapNoteRequest { AccountId = user.Id }));

        Assert.Equal(allowed ? user.Id : null, _note.AssigneeId);
        Assert.Equal(allowed ? null : MapNoteMessages.AssigneeInvalid, exception is null ? null : TextErrors.TextOf(exception));
    }

    [Fact]
    public async Task ResolveAsync_TwiceAndOpenedAgain_KeepsTheFirstMomentThenClearsIt()
    {
        await _sut.ResolveAsync(UserId, _note.Id, new ResolveMapNoteRequest { Resolved = true });
        await _sut.ResolveAsync(Guid.NewGuid(), _note.Id, new ResolveMapNoteRequest { Resolved = true });
        Assert.Equal((_time.GetUtcNow().UtcDateTime, UserId), (_note.ResolvedAt, _note.ResolverId));

        await _sut.ResolveAsync(UserId, _note.Id, new ResolveMapNoteRequest { Resolved = false });

        Assert.Equal((null, null), (_note.ResolvedAt, _note.ResolverId));
    }

    [Fact]
    public async Task ReplyAsync_Valid_AddsReplyAndRaisesTheVersion()
    {
        await _sut.ReplyAsync(UserId, _note.Id, new MapNoteTextRequest { Text = "Done" });

        _notes.Verify(n => n.AddReply(It.Is<MapNoteReply>(r => r.NoteId == _note.Id && r.AuthorId == UserId && r.Text == "Done")), Times.Once);
        Assert.Equal(4, _note.Version);
    }

    [Fact]
    public async Task DeleteAsync_Note_RemovesItAndTellsTheOthers()
    {
        await _sut.DeleteAsync(_note.Id);

        _notes.Verify(n => n.Remove(_note), Times.Once);
        _editor.Verify(e => e.NoteDeleted(_note.MapId, _note.Id), Times.Once);
    }
}
