using Microsoft.EntityFrameworkCore;

namespace MythByte.IntegrationTests.Persistence;

public class MythByteDbContextTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly FixedTimeProvider _time = new(Start);
    private readonly TestDbContext _sut;

    public MythByteDbContextTests()
    {
        _sut = TestDbContext.CreateSqlite(_time);
    }

    public void Dispose() => _sut.Dispose();

    [Fact]
    public async Task SaveChangesAsync_NewEntity_SetsCreatedAtAndUpdatedAt()
    {
        var entity = new TestEntity { Name = "Mossling" };

        _sut.TestEntities.Add(entity);
        await _sut.SaveChangesAsync();

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Equal(Start.UtcDateTime, entity.CreatedAt);
        Assert.Equal(Start.UtcDateTime, entity.UpdatedAt);
        Assert.Null(entity.DeletedAt);
    }

    [Fact]
    public async Task SaveChangesAsync_NewEntityWithCreatedAt_KeepsGivenCreatedAt()
    {
        var seeded = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var entity = new TestEntity { Name = "Seeded", CreatedAt = seeded };

        _sut.TestEntities.Add(entity);
        await _sut.SaveChangesAsync();

        Assert.Equal(seeded, entity.CreatedAt);
        Assert.Equal(seeded, entity.UpdatedAt);
    }

    [Fact]
    public async Task SaveChangesAsync_ModifiedEntity_UpdatesUpdatedAtAndKeepsCreatedAt()
    {
        var entity = await AddAsync("Mossling");
        _time.Now = Start.AddHours(1);

        entity.Name = "Ashwing";
        entity.CreatedAt = Start.UtcDateTime.AddYears(-1);
        await _sut.SaveChangesAsync();
        var stored = await ReloadAsync(entity.Id);

        Assert.Equal(Start.UtcDateTime, stored.CreatedAt);
        Assert.Equal(Start.UtcDateTime.AddHours(1), stored.UpdatedAt);
    }

    [Fact]
    public async Task SaveChangesAsync_RemovedEntity_SoftDeletesRow()
    {
        var entity = await AddAsync("Mossling");
        _time.Now = Start.AddHours(2);

        _sut.TestEntities.Remove(entity);
        await _sut.SaveChangesAsync();
        var stored = await ReloadAsync(entity.Id);

        Assert.Equal(Start.UtcDateTime.AddHours(2), stored.DeletedAt);
        Assert.Equal(Start.UtcDateTime.AddHours(2), stored.UpdatedAt);
    }

    [Fact]
    public async Task Query_SoftDeletedEntity_IsFilteredOut()
    {
        var kept = await AddAsync("Kept");
        var removed = await AddAsync("Removed");
        _sut.TestEntities.Remove(removed);
        await _sut.SaveChangesAsync();
        _sut.ChangeTracker.Clear();

        var result = await _sut.TestEntities.ToListAsync();

        Assert.Equal(kept.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task Query_StoredDateTimes_AreUtc()
    {
        var entity = await AddAsync("Mossling");

        var stored = await ReloadAsync(entity.Id);

        Assert.Equal(DateTimeKind.Utc, stored.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, stored.UpdatedAt.Kind);
    }

    private async Task<TestEntity> AddAsync(string name)
    {
        var entity = new TestEntity { Name = name };
        _sut.TestEntities.Add(entity);
        await _sut.SaveChangesAsync();

        return entity;
    }

    private async Task<TestEntity> ReloadAsync(Guid id)
    {
        _sut.ChangeTracker.Clear();

        return await _sut.TestEntities.IgnoreQueryFilters().SingleAsync(e => e.Id == id);
    }
}
