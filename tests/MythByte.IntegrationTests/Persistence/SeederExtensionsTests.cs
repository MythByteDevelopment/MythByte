using Microsoft.EntityFrameworkCore;
using MythByte.Infrastructure.Seeding;

namespace MythByte.IntegrationTests.Persistence;

public class SeederExtensionsTests : IDisposable
{
    private static readonly Guid FirstId = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid SecondId = new("00000000-0000-0000-0000-000000000002");

    private readonly TestDbContext _sut = TestDbContext.CreateSqlite(TimeProvider.System);

    public void Dispose() => _sut.Dispose();

    [Fact]
    public async Task SeedIfEmptyAsync_EmptyTable_AddsRowsWithFixedIds()
    {
        var seeded = await _sut.SeedIfEmptyAsync(Rows);

        Assert.True(seeded);
        Assert.Equal([FirstId, SecondId], await _sut.TestEntities.OrderBy(e => e.Name).Select(e => e.Id).ToListAsync());
    }

    [Fact]
    public async Task SeedIfEmptyAsync_TableHasRows_AddsNothing()
    {
        _sut.TestEntities.Add(new TestEntity { Name = "Existing" });
        await _sut.SaveChangesAsync();

        var seeded = await _sut.SeedIfEmptyAsync(Rows);

        Assert.False(seeded);
        Assert.Equal(1, await _sut.TestEntities.CountAsync());
    }

    [Fact]
    public async Task SeedIfEmptyAsync_OnlySoftDeletedRows_AddsNothing()
    {
        var existing = new TestEntity { Name = "Existing" };
        _sut.TestEntities.Add(existing);
        await _sut.SaveChangesAsync();
        _sut.TestEntities.Remove(existing);
        await _sut.SaveChangesAsync();

        var seeded = await _sut.SeedIfEmptyAsync(Rows);

        Assert.False(seeded);
        Assert.Equal(1, await _sut.TestEntities.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public void SeedIfEmpty_EmptyTable_AddsRows()
    {
        var seeded = _sut.SeedIfEmpty(Rows);

        Assert.True(seeded);
        Assert.Equal(2, _sut.TestEntities.Count());
    }

    [Fact]
    public void SeedIfEmpty_TableHasRows_AddsNothing()
    {
        _sut.TestEntities.Add(new TestEntity { Name = "Existing" });
        _sut.SaveChanges();

        var seeded = _sut.SeedIfEmpty(Rows);

        Assert.False(seeded);
        Assert.Equal(1, _sut.TestEntities.Count());
    }

    private static IEnumerable<TestEntity> Rows() =>
    [
        new TestEntity { Id = FirstId, Name = "First" },
        new TestEntity { Id = SecondId, Name = "Second" }
    ];
}
