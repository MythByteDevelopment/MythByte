using Microsoft.Extensions.Options;
using Moq;
using MythByte.Application.Accounts;

namespace MythByte.UnitTests.Application;

public class LoginLockoutTests
{
    private readonly Mock<TimeProvider> _time = new();
    private readonly LoginLockout _sut;
    private DateTimeOffset _now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    public LoginLockoutTests()
    {
        _time.Setup(t => t.GetUtcNow()).Returns(() => _now);
        _sut = new LoginLockout(Options.Create(new LoginLockoutOptions
        {
            MaxFailures = 3,
            WindowMinutes = 10,
            LockoutMinutes = 20,
            IpPermitLimit = 10,
            IpWindowSeconds = 60
        }), _time.Object);
    }

    private void FailTimes(string login, int times)
    {
        for (var i = 0; i < times; i++)
        {
            Assert.True(_sut.TryStart(login));
            _sut.Fail(login);
        }
    }

    [Fact]
    public void TryStart_OneBelowLimit_IsAllowed()
    {
        FailTimes("mira", 2);

        Assert.True(_sut.TryStart("mira"));
    }

    [Fact]
    public void TryStart_LimitReached_IsRefused()
    {
        FailTimes("mira", 3);

        Assert.False(_sut.TryStart("mira"));
    }

    [Fact]
    public void TryStart_OtherCase_SharesTheCount()
    {
        FailTimes("mira", 3);

        Assert.False(_sut.TryStart("MIRA"));
    }

    [Fact]
    public void TryStart_OtherLogin_IsNotLocked()
    {
        FailTimes("mira", 3);

        Assert.True(_sut.TryStart("bram"));
    }

    [Fact]
    public void TryStart_JustBeforeLockoutEnds_IsRefused()
    {
        FailTimes("mira", 3);
        _now = _now.AddMinutes(20).AddTicks(-1);

        Assert.False(_sut.TryStart("mira"));
    }

    [Fact]
    public void TryStart_LockoutEnded_StartsWithAFreshCount()
    {
        FailTimes("mira", 3);
        _now = _now.AddMinutes(20);

        FailTimes("mira", 3);

        Assert.False(_sut.TryStart("mira"));
    }

    [Fact]
    public void TryStart_RefusedAttempts_DoNotExtendTheLockout()
    {
        FailTimes("mira", 3);
        _now = _now.AddMinutes(19);
        _sut.TryStart("mira");
        _now = _now.AddMinutes(1);

        Assert.True(_sut.TryStart("mira"));
    }

    [Fact]
    public void TryStart_WindowPassed_ForgetsOldFailures()
    {
        FailTimes("mira", 2);
        _now = _now.AddMinutes(10);

        FailTimes("mira", 2);

        Assert.True(_sut.TryStart("mira"));
    }

    [Fact]
    public void TryStart_ParallelAttempts_NeverAllowsMoreThanTheLimit()
    {
        var allowed = 0;

        Parallel.For(0, 100, _ =>
        {
            if (_sut.TryStart("mira"))
                Interlocked.Increment(ref allowed);
        });

        Assert.Equal(3, allowed);
    }

    [Fact]
    public void Reset_AfterFailures_ClearsTheCount()
    {
        FailTimes("mira", 2);
        _sut.Reset("mira");

        FailTimes("mira", 2);

        Assert.True(_sut.TryStart("mira"));
    }

    [Fact]
    public void Fail_ReportsTheLockExactlyOnce()
    {
        _sut.TryStart("mira");
        var first = _sut.Fail("mira");
        _sut.TryStart("mira");
        _sut.TryStart("mira");
        var third = _sut.Fail("mira");
        var again = _sut.Fail("mira");

        Assert.False(first);
        Assert.True(third);
        Assert.False(again);
    }
}
