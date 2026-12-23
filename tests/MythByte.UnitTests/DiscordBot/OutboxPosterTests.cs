using Microsoft.Extensions.Logging;
using Moq;
using MythByte.DiscordBot.Discord;
using MythByte.DiscordBot.Outbox;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;

namespace MythByte.UnitTests.DiscordBot;

public class OutboxPosterTests
{
    private readonly Mock<IDiscordOutboxRepository> _messages = new();
    private readonly Mock<IDiscordClient> _discord = new();
    private readonly Mock<ILogger<OutboxPoster>> _logger = new();
    private readonly ManualTimeProvider _time = new();
    private readonly List<DiscordOutboxMessage> _outbox = [];
    private readonly OutboxPoster _sut;

    public OutboxPosterTests()
    {
        _messages.Setup(m => m.GetDueChannelKeysAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DateTime now, CancellationToken _) => [.. Due(now).Select(m => m.ChannelKey).Distinct()]);
        _messages.Setup(m => m.GetDueIdsAsync(It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, DateTime now, int count, CancellationToken _) => [.. Due(now).Where(m => m.ChannelKey == key).Select(m => m.Id).Take(count)]);
        _messages.Setup(m => m.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Guid id) => _outbox.Find(m => m.Id == id));

        SetupPost(PostResult.Posted);
        SetupFind(PostResult.NotFound);

        var options = BotSamples.Options(postsPerMinute: 2, maxAttempts: 3);
        _sut = new OutboxPoster(_messages.Object, _discord.Object, new ChannelRateLimiter(options, _time), options, _time, _logger.Object);
    }

    private IEnumerable<DiscordOutboxMessage> Due(DateTime now) =>
        _outbox.Where(m => m.Status == DiscordOutboxStatus.Pending && (m.NextAttemptAt is null || m.NextAttemptAt <= now));

    private void SetupPost(PostResult result) =>
        _discord.Setup(d => d.PostAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<DiscordOutboxMessage>(), It.IsAny<CancellationToken>())).ReturnsAsync(result);

    private void SetupFind(PostResult result) =>
        _discord.Setup(d => d.FindPostedAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<DiscordOutboxMessage>(), It.IsAny<CancellationToken>())).ReturnsAsync(result);

    private void VerifyPosts(int count) =>
        _discord.Verify(d => d.PostAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<DiscordOutboxMessage>(), It.IsAny<CancellationToken>()), Times.Exactly(count));

    private void VerifyLog(LogLevel level, int count) =>
        _logger.Verify(l => l.Log(level, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Exactly(count));

    private DiscordOutboxMessage Add(DiscordMessageType type = DiscordMessageType.RareSpawn)
    {
        var message = BotSamples.Message(type);
        _outbox.Add(message);

        return message;
    }

    [Theory]
    [InlineData(DiscordMessageType.RareSpawn, BotSamples.TextChannelId, false)]
    [InlineData(DiscordMessageType.BugReport, BotSamples.ForumChannelId, true)]
    public async Task PostDueAsync_NewMessage_PostsToConfiguredChannelAndMarksSent(DiscordMessageType type, string channelId, bool isForum)
    {
        var message = Add(type);

        await _sut.PostDueAsync(CancellationToken.None);

        _discord.Verify(d => d.PostAsync(channelId, isForum, message, It.IsAny<CancellationToken>()), Times.Exactly(1));
        _discord.Verify(d => d.FindPostedAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<DiscordOutboxMessage>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(DiscordOutboxStatus.Sent, message.Status);
        Assert.Equal(_time.Now.UtcDateTime, message.SentAt);
        Assert.Equal(1, message.Attempts);
    }

    [Fact]
    public async Task PostDueAsync_SentMessage_IsNotPostedAgain()
    {
        Add();

        await _sut.PostDueAsync(CancellationToken.None);
        _time.Now += TimeSpan.FromHours(2);
        await _sut.PostDueAsync(CancellationToken.None);

        VerifyPosts(1);
    }

    [Fact]
    public async Task PostDueAsync_SavingSentFailedEarlier_FindsPostAndDoesNotPostAgain()
    {
        var message = Add();
        var saves = 0;
        _messages.Setup(m => m.SaveAsync(It.IsAny<CancellationToken>())).Returns(() => ++saves == 2 ? throw new InvalidOperationException("Database is down.") : Task.CompletedTask);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.PostDueAsync(CancellationToken.None));
        message.Status = DiscordOutboxStatus.Pending;
        message.NextAttemptAt = _time.Now.UtcDateTime;
        SetupFind(PostResult.Posted);

        await _sut.PostDueAsync(CancellationToken.None);

        VerifyPosts(1);
        Assert.Equal(DiscordOutboxStatus.Sent, message.Status);
    }

    [Theory]
    [InlineData(DiscordMessageType.Release, LogLevel.Information)]
    [InlineData(DiscordMessageType.WorldBoss, LogLevel.Warning)]
    public async Task PostDueAsync_ChannelOffOrUnknown_SkipsMessage(DiscordMessageType type, LogLevel level)
    {
        var message = Add(type);

        await _sut.PostDueAsync(CancellationToken.None);

        VerifyPosts(0);
        VerifyLog(level, 1);
        Assert.Equal(DiscordOutboxStatus.Skipped, message.Status);
        Assert.Null(message.SentAt);
    }

    [Fact]
    public async Task PostDueAsync_Rejected_RetriesWithBackoffAndLogsAfterLastAttempt()
    {
        SetupPost(new PostResult(PostOutcome.Rejected, "Discord answered 400"));
        var message = Add();

        await _sut.PostDueAsync(CancellationToken.None);
        Assert.Equal(_time.Now.UtcDateTime.AddSeconds(10), message.NextAttemptAt);
        await _sut.PostDueAsync(CancellationToken.None);
        VerifyPosts(1);

        _time.Now += TimeSpan.FromSeconds(10);
        await _sut.PostDueAsync(CancellationToken.None);
        Assert.Equal(_time.Now.UtcDateTime.AddSeconds(20), message.NextAttemptAt);
        Assert.Equal(DiscordOutboxStatus.Pending, message.Status);
        VerifyLog(LogLevel.Error, 0);

        _time.Now += TimeSpan.FromMinutes(2);
        await _sut.PostDueAsync(CancellationToken.None);

        VerifyPosts(3);
        VerifyLog(LogLevel.Error, 1);
        Assert.Equal(DiscordOutboxStatus.Failed, message.Status);
        Assert.Equal("Discord answered 400", message.LastError);
    }

    [Fact]
    public async Task PostDueAsync_DiscordDown_StopsAndLeavesOtherMessagesUntouched()
    {
        SetupPost(new PostResult(PostOutcome.Unavailable, "Connection refused"));
        var first = Add();
        var second = Add();
        var other = Add(DiscordMessageType.BugReport);

        await _sut.PostDueAsync(CancellationToken.None);

        VerifyPosts(1);
        Assert.Equal(1, first.Attempts);
        Assert.Equal(0, second.Attempts);
        Assert.Equal(0, other.Attempts);
    }

    [Fact]
    public async Task PostDueAsync_RateLimitedByDiscord_WaitsWithoutUsingAnAttempt()
    {
        SetupPost(new PostResult(PostOutcome.RateLimited, "Discord answered 429", TimeSpan.FromSeconds(7)));
        var message = Add();
        var second = Add();
        var other = Add(DiscordMessageType.BugReport);

        await _sut.PostDueAsync(CancellationToken.None);

        Assert.Equal(0, message.Attempts);
        Assert.Equal(_time.Now.UtcDateTime.AddSeconds(7), message.NextAttemptAt);
        Assert.Equal(0, second.Attempts);
        Assert.NotNull(other.NextAttemptAt);
    }

    [Fact]
    public async Task PostDueAsync_MoreThanLimit_PostsRestAfterAMinute()
    {
        Add();
        Add();
        var third = Add();

        await _sut.PostDueAsync(CancellationToken.None);
        VerifyPosts(2);
        Assert.Equal(DiscordOutboxStatus.Pending, third.Status);
        _time.Now += TimeSpan.FromMinutes(1);
        await _sut.PostDueAsync(CancellationToken.None);

        VerifyPosts(3);
        Assert.Equal(DiscordOutboxStatus.Sent, third.Status);
    }
}
