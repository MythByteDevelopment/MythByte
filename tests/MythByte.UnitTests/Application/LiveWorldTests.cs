using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MythByte.Application.World.Backups;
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
        var services = new ServiceCollection().AddScoped(_ => _documents.Object).BuildServiceProvider();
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

    private Task<WorldRestore> RestoreOldMap()
    {
        var stored = new WorldBackupDocument { DocumentId = _document.Id, Name = "town", Content = Map };
        return Task.FromResult(WorldRestore.One(_document, stored, _tom.UserId));
    }

    [Fact]
    public async Task RestoreAsync_OpenMap_SavesFirstAndEveryoneLoadsTheRestoredMap()
    {
        await Join(_mira);
        await Join(_tom);
        await _sut.EditAsync(_mira.ConnectionId, Spawn(1));

        await _sut.RestoreAsync(null, () =>
        {
            Assert.Contains("spawnX", _document.Content);
            return RestoreOldMap();
        }, "tom");

        Receiver("c1,c2").Verify(r => r.Restored(_document.Id, "tom"), Times.Once);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.EditAsync(_mira.ConnectionId, Spawn(0, 2)));
        var joined = await Join(_mira);
        Assert.Equal(5, joined.Sequence);
        Assert.DoesNotContain("spawnX", joined.Content);
    }

    [Fact]
    public async Task RestoreAsync_EditDuringTheRestore_IsRefusedSoItIsSentAgain()
    {
        await Join(_mira);

        await _sut.RestoreAsync(_document.Id, async () =>
        {
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.EditAsync(_mira.ConnectionId, Spawn(1)));
            return await RestoreOldMap();
        }, "tom");
    }

    [Fact]
    public async Task RestoreAsync_JoinDuringTheRestore_WaitsForTheRestoredMap()
    {
        _document.Content = Map.Replace("[]", "[ ]");
        Task<LiveJoined>? joining = null;

        await _sut.RestoreAsync(null, async () =>
        {
            joining = Join(_mira);
            await Task.Delay(50);
            Assert.False(joining.IsCompleted);
            return await RestoreOldMap();
        }, "tom");

        Assert.Equal(4, (await joining!).Sequence);
    }

    [Fact]
    public async Task RestoreAsync_Failed_LetsEveryoneContinue()
    {
        await Join(_mira);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.RestoreAsync(null, () => throw new InvalidOperationException(), "tom"));

        await _sut.EditAsync(_mira.ConnectionId, Spawn(1));
        Receiver("c1").Verify(r => r.Accepted(_document.Id, 1, 4), Times.Once);
        Receiver("c1").Verify(r => r.Restored(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task SaveAllAsync_DatabaseDown_Throws()
    {
        await Join(_mira);
        await _sut.EditAsync(_mira.ConnectionId, Spawn(1));
        _documents.Setup(d => d.TrySaveAsync()).ThrowsAsync(new InvalidOperationException());

        await Assert.ThrowsAsync<InvalidOperationException>(_sut.SaveAllAsync);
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
