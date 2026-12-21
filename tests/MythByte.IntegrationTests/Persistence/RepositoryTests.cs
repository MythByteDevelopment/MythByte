using Microsoft.EntityFrameworkCore;
using MythByte.Infrastructure.Repositories;

namespace MythByte.IntegrationTests.Persistence;

public class RepositoryTests : IDisposable
{
    private readonly TestDbContext _context;
    private readonly Repository<TestEntity> _sut;

    public RepositoryTests()
    {
        _context = TestDbContext.CreateSqlite(new FixedTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));
        _sut = new Repository<TestEntity>(_context);
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task GetByIdAsync_ExistingEntity_ReturnsEntity()
    {
        var entity = new TestEntity { Name = "Mossling" };
        await _sut.AddAsync(entity);
        _context.ChangeTracker.Clear();

        var result = await _sut.GetByIdAsync(entity.Id);

        Assert.NotNull(result);
        Assert.Equal("Mossling", result.Name);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        var result = await _sut.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_SoftDeletedEntity_ReturnsNull()
    {
        var entity = new TestEntity { Name = "Mossling" };
        await _sut.AddAsync(entity);
        await _sut.DeleteAsync(entity);
        _context.ChangeTracker.Clear();

        var result = await _sut.GetByIdAsync(entity.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_WithSoftDeletedEntity_ReturnsOnlyActiveEntities()
    {
        var kept = new TestEntity { Name = "Kept" };
        var removed = new TestEntity { Name = "Removed" };
        await _sut.AddAsync(kept);
        await _sut.AddAsync(removed);
        await _sut.DeleteAsync(removed);
        _context.ChangeTracker.Clear();

        var result = await _sut.GetAllAsync();

        Assert.Equal(kept.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task UpdateAsync_DetachedEntity_SavesChanges()
    {
        var entity = new TestEntity { Name = "Mossling" };
        await _sut.AddAsync(entity);
        _context.ChangeTracker.Clear();

        await _sut.UpdateAsync(new TestEntity { Id = entity.Id, Name = "Ashwing", CreatedAt = entity.CreatedAt });
        _context.ChangeTracker.Clear();
        var result = await _sut.GetByIdAsync(entity.Id);

        Assert.Equal("Ashwing", result!.Name);
    }

    [Fact]
    public async Task DeleteAsync_ExistingEntity_KeepsRowWithDeletedAt()
    {
        var entity = new TestEntity { Name = "Mossling" };
        await _sut.AddAsync(entity);

        await _sut.DeleteAsync(entity);
        _context.ChangeTracker.Clear();
        var stored = await _context.TestEntities.IgnoreQueryFilters().SingleAsync(e => e.Id == entity.Id);

        Assert.NotNull(stored.DeletedAt);
    }
}
