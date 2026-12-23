using MythByte.DiscordBot.Outbox;

namespace MythByte.UnitTests.DiscordBot;

public class ChannelRateLimiterTests
{
    private readonly ManualTimeProvider _time = new();
    private readonly ChannelRateLimiter _sut;

    public ChannelRateLimiterTests()
    {
        _sut = new ChannelRateLimiter(BotSamples.Options(postsPerMinute: 2), _time);
    }

    [Fact]
    public void Available_LimitReached_ReturnsZeroForThatChannelOnly()
    {
        _sut.Record("a");
        _sut.Record("a");

        Assert.Equal(0, _sut.Available("a"));
        Assert.Equal(2, _sut.Available("b"));
    }

    [Fact]
    public void Available_ExactlyOneMinuteLater_FreesThePost()
    {
        _sut.Record("a");
        _time.Now += TimeSpan.FromSeconds(30);
        _sut.Record("a");
        _time.Now += TimeSpan.FromSeconds(30);

        Assert.Equal(1, _sut.Available("a"));
    }

    [Fact]
    public void Available_PausedChannel_ReturnsZeroUntilPauseEnds()
    {
        _sut.Pause("a", TimeSpan.FromSeconds(5));

        Assert.Equal(0, _sut.Available("a"));
        _time.Now += TimeSpan.FromSeconds(5);
        Assert.Equal(2, _sut.Available("a"));
    }
}
