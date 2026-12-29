using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Infrastructure.Repositories;
using MythByte.IntegrationTests.Persistence;

namespace MythByte.IntegrationTests.Discord;

public class DiscordOutboxRepositoryTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

    private readonly TestDbContext _context = TestDbContext.CreateSqlite(TimeProvider.System);
    private readonly DiscordOutboxRepository _sut;

    public DiscordOutboxRepositoryTests()
    {
        _sut = new DiscordOutboxRepository(_context);
    }

    public void Dispose() => _context.Dispose();

    private async Task<DiscordOutboxMessage> AddAsync(int minute = 0, string channelKey = "RareSpawn", DiscordOutboxStatus status = DiscordOutboxStatus.Pending, DateTime? nextAttemptAt = null)
    {
        var message = new DiscordOutboxMessage
        {
            Type = DiscordMessageType.RareSpawn,
            ChannelKey = channelKey,
            Title = "Rare companion",
            Text = "A Mossling appeared.",
            Fields = [new DiscordOutboxField { Name = "Region", Value = "Forest", Inline = true }],
            Image = [1, 2, 3],
            ForumTags = ["Open", "Client"],
            Status = status,
            NextAttemptAt = nextAttemptAt,
            CreatedAt = Now.AddHours(-1).AddMinutes(minute)
        };
        await _sut.AddAsync(message);
        _context.ChangeTracker.Clear();

        return message;
    }

    [Fact]
    public async Task GetByIdAsync_SavedMessage_ReturnsFieldsTagsAndImage()
    {
        var message = await AddAsync();

        var result = await _sut.GetByIdAsync(message.Id);

        Assert.NotNull(result);
        Assert.Equal("Forest", Assert.Single(result.Fields).Value);
        Assert.Equal(["Open", "Client"], result.ForumTags);
        Assert.Equal([1, 2, 3], result.Image);
    }

    [Fact]
    public async Task GetDueIdsAsync_MixedMessages_ReturnsOldestDuePendingFirst()
    {
        var newest = await AddAsync(minute: 3);
        var retry = await AddAsync(minute: 1, nextAttemptAt: Now);
        await AddAsync(nextAttemptAt: Now.AddSeconds(1));
        await AddAsync(status: DiscordOutboxStatus.Sent);
        await AddAsync(status: DiscordOutboxStatus.Failed);
        await AddAsync(status: DiscordOutboxStatus.Skipped);
        await AddAsync(channelKey: "BugReport");

        var ids = await _sut.GetDueIdsAsync("RareSpawn", Now, 10);
        var limited = await _sut.GetDueIdsAsync("RareSpawn", Now, 1);

        Assert.Equal([retry.Id, newest.Id], ids);
        Assert.Equal([retry.Id], limited);
    }

    [Fact]
    public async Task GetDueChannelKeysAsync_MixedMessages_ReturnsDistinctDueKeys()
    {
        await AddAsync();
        await AddAsync();
        await AddAsync(channelKey: "BugReport");
        await AddAsync(channelKey: "Release", status: DiscordOutboxStatus.Sent);

        var keys = await _sut.GetDueChannelKeysAsync(Now);

        Assert.Equal(["BugReport", "RareSpawn"], keys.Order());
    }
}
