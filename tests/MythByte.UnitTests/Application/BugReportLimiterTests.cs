using MythByte.Application.BugReports;
using MythByte.UnitTests.DiscordBot;

namespace MythByte.UnitTests.Application;

public class BugReportLimiterTests
{
    private static readonly Guid Mira = Guid.Parse("5a1c2f0e-0000-4000-8000-000000000001");
    private static readonly Guid Tom = Guid.Parse("5a1c2f0e-0000-4000-8000-000000000002");

    private readonly ManualTimeProvider _time = new();
    private readonly BugReportLimiter _sut;

    public BugReportLimiterTests()
    {
        _sut = new BugReportLimiter(Microsoft.Extensions.Options.Options.Create(new BugReportOptions { MinutesBetweenReports = 5 }), _time);
    }

    [Fact]
    public void TryReserve_FirstReport_IsAllowed()
    {
        Assert.True(_sut.TryReserve(Mira, out _));
    }

    [Fact]
    public void TryReserve_SecondReportWithinInterval_ReturnsRemainingTime()
    {
        _sut.TryReserve(Mira, out _);
        _time.Now += TimeSpan.FromMinutes(2);

        var allowed = _sut.TryReserve(Mira, out var wait);

        Assert.False(allowed);
        Assert.Equal(TimeSpan.FromMinutes(3), wait);
    }

    [Fact]
    public void TryReserve_ExactlyAfterInterval_IsAllowed()
    {
        _sut.TryReserve(Mira, out _);
        _time.Now += TimeSpan.FromMinutes(5);

        Assert.True(_sut.TryReserve(Mira, out _));
    }

    [Fact]
    public void TryReserve_OtherAccount_IsAllowed()
    {
        _sut.TryReserve(Mira, out _);

        Assert.True(_sut.TryReserve(Tom, out _));
    }

    [Fact]
    public void Release_ReservedAccount_MayReportAgain()
    {
        _sut.TryReserve(Mira, out _);

        _sut.Release(Mira);

        Assert.True(_sut.TryReserve(Mira, out _));
    }

    [Fact]
    public void TryReserve_ManyAtTheSameTime_AllowsOne()
    {
        var allowed = 0;

        Parallel.For(0, 100, _ =>
        {
            if (_sut.TryReserve(Mira, out var _))
                Interlocked.Increment(ref allowed);
        });

        Assert.Equal(1, allowed);
    }
}
