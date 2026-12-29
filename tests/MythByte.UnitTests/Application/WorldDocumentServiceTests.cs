using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MythByte.Application.World;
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
    private readonly WorldDocument _document = new() { Id = Guid.NewGuid(), Name = "town", Content = Map, Version = 3 };
    private readonly WorldDocumentService _sut;

    public WorldDocumentServiceTests()
    {
        _sut = new WorldDocumentService(_documents.Object, NullLogger<WorldDocumentService>.Instance);
        _documents.Setup(d => d.FindAsync(WorldDocumentKind.Map, _document.Id, false)).ReturnsAsync(_document);
        _documents.Setup(d => d.GetInfoAsync(_document.Id)).ReturnsAsync(() => new WorldDocumentInfo(_document.Id, _document.Name, _document.Version, default, "mira", false));
        _documents.Setup(d => d.TrySaveAsync()).ReturnsAsync(true);
    }

    [Fact]
    public async Task SaveAsync_CurrentVersion_StoresContentAndRaisesVersion()
    {
        var result = await _sut.SaveAsync(UserId, WorldDocumentType.Map, _document.Id, new SaveWorldDocumentRequest { Version = 3, Content = Map });

        Assert.Equal(4, result.Version);
        Assert.Equal(UserId, _document.EditorId);
        _documents.Verify(d => d.TrySaveAsync(), Times.Once);
    }

    [Fact]
    public async Task SaveAsync_OldVersion_ThrowsConflictWithEditorAndSavesNothing()
    {
        var exception = await Assert.ThrowsAsync<ConflictException>(() => _sut.SaveAsync(UserId, WorldDocumentType.Map, _document.Id, new SaveWorldDocumentRequest { Version = 2, Content = Map }));

        Assert.Equal("mira", TextErrors.TextOf(exception)!.Arguments!["editor"]);
        _documents.Verify(d => d.TrySaveAsync(), Times.Never);
    }

    [Fact]
    public async Task SaveAsync_SavedByOtherAtTheSameMoment_ThrowsConflict()
    {
        _documents.Setup(d => d.TrySaveAsync()).ReturnsAsync(false);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.SaveAsync(UserId, WorldDocumentType.Map, _document.Id, new SaveWorldDocumentRequest { Version = 3, Content = Map }));
    }

    [Fact]
    public async Task SaveAsync_UnknownId_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.SaveAsync(UserId, WorldDocumentType.Map, Guid.NewGuid(), new SaveWorldDocumentRequest { Content = Map }));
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
    public async Task ListAsync_UnknownType_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.ListAsync((WorldDocumentType)9, false));
    }
}
