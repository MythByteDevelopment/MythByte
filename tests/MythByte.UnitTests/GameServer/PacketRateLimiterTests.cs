using MythByte.GameServer.Packets;

namespace MythByte.UnitTests.GameServer;

public class PacketRateLimiterTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    private readonly PacketRateLimiter _sut = new(maxPacketsPerSecond: 5, throttledSecondsBeforeKick: 3);

    private RateLimitDecision Send(int count, DateTimeOffset at)
    {
        var decision = RateLimitDecision.Allowed;
        for (var i = 0; i < count; i++)
            decision = _sut.Register(at);
        return decision;
    }

    [Fact]
    public void Register_ExactlyMaxPackets_AllowsLast()
    {
        var decision = Send(5, Start);

        Assert.Equal(RateLimitDecision.Allowed, decision);
    }

    [Fact]
    public void Register_OneAboveMax_Throttles()
    {
        Send(5, Start);

        var decision = _sut.Register(Start);

        Assert.Equal(RateLimitDecision.Throttled, decision);
    }

    [Fact]
    public void Register_MoreAfterThrottle_DropsWithoutThrottlingAgain()
    {
        Send(6, Start);

        var decision = _sut.Register(Start.AddMilliseconds(500));

        Assert.Equal(RateLimitDecision.Dropped, decision);
    }

    [Fact]
    public void Register_NextSecond_StartsNewWindow()
    {
        Send(8, Start);

        var decision = _sut.Register(Start.AddSeconds(1));

        Assert.Equal(RateLimitDecision.Allowed, decision);
    }

    [Fact]
    public void Register_ThrottledThreeSecondsInARow_Kicks()
    {
        Send(6, Start);
        Send(6, Start.AddSeconds(1));

        var decision = Send(6, Start.AddSeconds(2));

        Assert.Equal(RateLimitDecision.Kick, decision);
    }

    [Fact]
    public void Register_CleanSecondBetweenFloods_ResetsCount()
    {
        Send(6, Start);
        Send(6, Start.AddSeconds(1));
        Send(1, Start.AddSeconds(2));
        Send(6, Start.AddSeconds(3));

        var decision = Send(6, Start.AddSeconds(4));

        Assert.Equal(RateLimitDecision.Throttled, decision);
    }

    [Fact]
    public void Register_SilenceBetweenFloods_ResetsCount()
    {
        Send(6, Start);
        Send(6, Start.AddSeconds(1));

        var decision = Send(6, Start.AddSeconds(10));

        Assert.Equal(RateLimitDecision.Throttled, decision);
    }
}
