using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MythByte.Application.World.Live;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;
using MythByte.UnitTests.DiscordBot;

namespace MythByte.UnitTests.Application;

public class LiveWorldTests
{
    private const string Map = """{"type":"map","width":2,"height":2,"layers":[]}""";

    private readonly WorldDocument _document = new() { Id = Guid.NewGuid(), Name = "town", Content = Map, Version = 3 };
    private readonly Mock<IWorldDocumentRepository> _documents = new();
    private readonly Mock<IWorldHistoryRepository> _history = new();
    private readonly Mock<ILiveEditors> _editors = new();
    private readonly Dictionary<string, Mock<ILiveEditor>> _receivers = [];
    private readonly ManualTimeProvider _time = new();
    private readonly LiveUser _mira = new("c1", Guid.NewGuid(), "mira");
    private readonly LiveUser _tom = new("c2", Guid.NewGuid(), "tom");
    private readonly LiveWorld _sut;

    public LiveWorldTests()
    {
        _documents.Setup(d => d.FindAsync(WorldDocumentKind.Map, _document.Id, false)).ReturnsAsync(() => _document.DeletedAt is null ? _document : null);
        _documents.Setup(d => d.GetByIdAsync(_document.Id)).ReturnsAsync(_document);
        _documents.Setup(d => d.TrySaveAsync()).ReturnsAsync(true);
        _editors.Setup(e => e.Of(It.IsAny<IReadOnlyList<string>>())).Returns((IReadOnlyList<string> ids) => Receiver(string.Join(',', ids.Order())).Object);
        var services = new ServiceCollection().AddScoped(_ => _documents.Object).AddScoped(_ => _history.Object).BuildServiceProvider();
        var options = Microsoft.Extensions.Options.Options.Create(new LiveEditingOptions { SaveSeconds = 1, KeepMinutes = 10 });
        _sut = new LiveWorld(services.GetRequiredService<IServiceScopeFactory>(), _editors.Object, options, _time, NullLogger<LiveWorld>.Instance);
    }

    private Mock<ILiveEditor> Receiver(string connections) => _receivers.TryGetValue(connections, out var receiver) ? receiver : _receivers[connections] = new Mock<ILiveEditor>();

    private Task<LiveJoined> Join(LiveUser user, Guid? editorId = null) => _sut.JoinAsync(user, new LiveJoinRequest(WorldDocumentType.Map, _document.Id, editorId ?? Guid.NewGuid()));

    private static LiveBatch Spawn(int x, int number = 1) => new() { Number = number, PropertyEdits = [new LivePropertyEdit("spawnX", x.ToString(), false)] };

    [Fact]
    public async Task EditAsync_TwoPeople_SendsTheEditToTheOtherAndAcceptsItForTheSender()
    {
        await Join(_mira);
        await Join(_tom);

        await _sut.EditAsync(_mira.ConnectionId, Spawn(1));

        Receiver("c2").Verify(r => r.Edited(_document.Id, 4, It.Is<LiveBatch>(b => b.PropertyEdits.Count == 1)), Times.Once);
        Receiver("c1").Verify(r => r.Accepted(_document.Id, 1, 4), Times.Once);
        Receiver("c1").Verify(r => r.Edited(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<LiveBatch>()), Times.Never);
    }

    [Fact]
    public async Task EditAsync_SameBatchAgain_IsAppliedOnce()
    {
        var editor = Guid.NewGuid();
        await Join(_mira, editor);
        await _sut.EditAsync(_mira.ConnectionId, Spawn(1));

        var again = await Join(_mira with { ConnectionId = "c3" }, editor);
        await _sut.EditAsync("c3", Spawn(1));

        Assert.Equal((4, 1), (again.Sequence, again.LastBatch));
        Receiver("c3").Verify(r => r.Accepted(_document.Id, 1, 4), Times.Once);
    }

    [Fact]
    public async Task EditAsync_NotJoined_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.EditAsync("x", Spawn(1)));
    }

    [Fact]
    public async Task JoinAsync_ReconnectedBeforeTheOldConnectionEnded_ReplacesThePerson()
    {
        var editor = Guid.NewGuid();
        await Join(_mira, editor);
        await Join(_tom);

        var joined = await Join(_mira with { ConnectionId = "c3" }, editor);
        await _sut.LeaveAsync("c1");

        Assert.Equal(["mira", "tom"], joined.People.Select(p => p.Name).Order());
        Assert.Equal(2, joined.People.Select(p => p.Color).Distinct().Count());
        Receiver("c2,c3").Verify(r => r.PeopleChanged(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<LivePerson>>()), Times.Never);
    }

    [Fact]
    public async Task SaveChangesAsync_AfterEdits_StoresContentVersionAndEditorOnce()
    {
        await Join(_mira);
        await _sut.EditAsync(_mira.ConnectionId, Spawn(1));
        await _sut.EditAsync(_mira.ConnectionId, Spawn(0, 2));

        await _sut.SaveChangesAsync();
        await _sut.SaveChangesAsync();

        Assert.Equal((5, _mira.UserId), (_document.Version, _document.EditorId));
        Assert.Contains("spawnX", _document.Content);
        _documents.Verify(d => d.TrySaveAsync(), Times.Once);
        Receiver("c1").Verify(r => r.Saved(_document.Id, 5), Times.Once);
    }

    [Fact]
    public async Task SaveChangesAsync_BatchesOfOneChange_AreStoredOnceAsOneChange()
    {
        var changes = new List<WorldChange>();
        var edits = new List<WorldEdit>();
        _history.Setup(h => h.Add(It.IsAny<IEnumerable<WorldChange>>(), It.IsAny<IEnumerable<WorldEdit>>())).Callback((IEnumerable<WorldChange> c, IEnumerable<WorldEdit> e) =>
        {
            changes.AddRange(c);
            edits.AddRange(e);
        });
        await Join(_mira);
        await _sut.EditAsync(_mira.ConnectionId, new LiveBatch { Number = 1, PropertyEdits = [new LivePropertyEdit("spawnX", "1", false, 4)] });
        await _sut.SaveChangesAsync();
        await _sut.EditAsync(_mira.ConnectionId, new LiveBatch { Number = 2, PropertyEdits = [new LivePropertyEdit("spawnY", "1", false, 4), new LivePropertyEdit("music", "x", true, 5)] });
        await _sut.SaveChangesAsync();
        await _sut.SaveChangesAsync();

        Assert.Equal([(4, WorldChangeKind.Edited, _mira.UserId), (5, WorldChangeKind.TurnedBack, _mira.UserId)], changes.Select(c => (c.Sequence, c.Kind, c.UserId!.Value)));
        Assert.Equal([("spawnX", changes[0].Id), ("spawnY", changes[0].Id), ("music", changes[1].Id)], edits.Select(e => (e.Name, e.ChangeId)));
        Assert.All(changes, c => Assert.Equal(_time.Now.UtcDateTime, c.CreatedAt));
    }

    [Fact]
    public async Task SaveChangesAsync_DatabaseDown_KeepsTheEditsAndTriesAgain()
    {
        await Join(_mira);
        await _sut.EditAsync(_mira.ConnectionId, Spawn(1));
        _documents.Setup(d => d.TrySaveAsync()).ThrowsAsync(new InvalidOperationException());
        await _sut.SaveChangesAsync();
        _documents.Setup(d => d.TrySaveAsync()).ReturnsAsync(true);

        await _sut.SaveChangesAsync();

        Receiver("c1").Verify(r => r.Saved(_document.Id, 4), Times.Once);
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    public async Task SaveChangesAsync_NobodyOnTheMap_ForgetsItAfterAWhile(int minutes, bool forgotten)
    {
        var session = (await Join(_mira)).SessionId;
        await _sut.LeaveAsync(_mira.ConnectionId);
        _time.Now += TimeSpan.FromMinutes(minutes);

        await _sut.SaveChangesAsync();

        Assert.Equal(forgotten, (await Join(_mira)).SessionId != session);
    }

    [Fact]
    public async Task DeleteAsync_OpenMap_SavesFirstTellsEveryoneAndRefusesEdits()
    {
        await Join(_mira);
        await Join(_tom);
        await _sut.EditAsync(_mira.ConnectionId, Spawn(1));

        await _sut.DeleteAsync(_document.Id, () =>
        {
            Assert.Equal(4, _document.Version);
            _document.DeletedAt = DateTime.UtcNow;
            return Task.CompletedTask;
        }, "tom");

        Receiver("c1,c2").Verify(r => r.Deleted(_document.Id, "tom"), Times.Once);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.EditAsync(_mira.ConnectionId, Spawn(0, 2)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Join(_mira));
    }

    [Fact]
    public async Task DeleteAsync_Failed_LetsEveryoneContinue()
    {
        await Join(_mira);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.DeleteAsync(_document.Id, () => throw new InvalidOperationException(), "tom"));

        await _sut.EditAsync(_mira.ConnectionId, Spawn(1));
        Receiver("c1").Verify(r => r.Accepted(_document.Id, 1, 4), Times.Once);
    }
}
