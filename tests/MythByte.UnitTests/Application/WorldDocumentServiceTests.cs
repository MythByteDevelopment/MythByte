using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MythByte.Application.World;
using MythByte.Application.World.Live;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.World;

namespace MythByte.UnitTests.Application;

public class WorldDocumentServiceTests
{
    private const string Map = """{"type":"map","width":2,"height":2,"layers":[]}""";
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IWorldDocumentRepository> _documents = new();
    private readonly Mock<IWorldHistoryRepository> _history = new();
    private readonly Mock<ILiveWorld> _live = new();
    private readonly WorldDocument _document = new() { Id = Guid.NewGuid(), Name = "town", Content = Map, Version = 3 };
    private readonly WorldDocumentService _sut;

    public WorldDocumentServiceTests()
    {
        _sut = new WorldDocumentService(_documents.Object, _history.Object, _live.Object, NullLogger<WorldDocumentService>.Instance);
        _documents.Setup(d => d.FindAsync(WorldDocumentKind.Map, _document.Id, false)).ReturnsAsync(_document);
        _documents.Setup(d => d.GetInfoAsync(_document.Id)).ReturnsAsync(() => new WorldDocumentInfo(_document.Id, _document.Name, _document.Version, default, "mira", false));
        _documents.Setup(d => d.TrySaveAsync()).ReturnsAsync(true);
        _live.Setup(l => l.RenameAsync(It.IsAny<Guid>(), It.IsAny<Func<Task<string>>>(), It.IsAny<string>())).Returns((Guid _, Func<Task<string>> rename, string _) => rename());
        _live.Setup(l => l.DeleteAsync(It.IsAny<Guid>(), It.IsAny<Func<Task>>(), It.IsAny<string>())).Returns((Guid _, Func<Task> delete, string _) => delete());
    }

    [Fact]
    public async Task RenameAsync_ChangedAtTheSameMoment_ThrowsConflictWithEditor()
    {
        _documents.Setup(d => d.TrySaveAsync()).ReturnsAsync(false);

        var exception = await Assert.ThrowsAsync<ConflictException>(() => _sut.RenameAsync("tom", WorldDocumentType.Map, _document.Id, new RenameWorldDocumentRequest { Name = "village" }));

        Assert.Equal("mira", TextErrors.TextOf(exception)!.Arguments!["editor"]);
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteAsync(UserId, "tom", WorldDocumentType.Map, Guid.NewGuid()));
    }

    [Fact]
    public async Task GetAsync_OpenLive_SavesTheLatestEditsFirst()
    {
        _live.Setup(l => l.SaveAsync(_document.Id)).Callback(() => _document.Content = "{}");

        var result = await _sut.GetAsync(WorldDocumentType.Map, _document.Id);

        Assert.Equal("{}", result.Content);
    }

    [Theory]
    [InlineData(false, "world_document.name_taken")]
    [InlineData(true, "world_document.name_deleted")]
    public async Task CreateAsync_NameInUse_ThrowsWithTheReason(bool deleted, string key)
    {
        _documents.Setup(d => d.FindNameAsync(WorldDocumentKind.Map, "town")).ReturnsAsync(new WorldDocumentInfo(_document.Id, "town", 1, default, null, deleted));

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(UserId, WorldDocumentType.Map, new CreateWorldDocumentRequest { Name = "town", Content = Map }));

        Assert.Equal(key, TextErrors.TextOf(exception)!.Key);
        _documents.Verify(d => d.AddAsync(It.IsAny<WorldDocument>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_NewMap_CountsAsAChangeByTheCreator()
    {
        var saved = new List<string>();
        WorldChange? change = null;
        _history.Setup(h => h.Add(It.IsAny<IEnumerable<WorldChange>>(), It.IsAny<IEnumerable<WorldEdit>>())).Callback((IEnumerable<WorldChange> changes, IEnumerable<WorldEdit> _) =>
        {
            change = changes.Single();
            saved.Add("history");
        });
        _documents.Setup(d => d.AddAsync(It.IsAny<WorldDocument>())).Callback((WorldDocument d) =>
        {
            Assert.Equal(d.Id, change!.DocumentId);
            saved.Add("map");
        });
        _documents.Setup(d => d.GetInfoAsync(It.IsAny<Guid>())).ReturnsAsync(new WorldDocumentInfo(_document.Id, "town", 1, default, "mira", false));

        await _sut.CreateAsync(UserId, WorldDocumentType.Map, new CreateWorldDocumentRequest { Name = "town", Content = Map });

        Assert.Equal(["history", "map"], saved);
        Assert.Equal((UserId, WorldChangeKind.Created, 1), (change!.UserId, change.Kind, change.Sequence));
    }

    [Fact]
    public async Task ListAsync_UnknownType_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.ListAsync((WorldDocumentType)9, false));
    }
}
