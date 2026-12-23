using MythByte.DiscordBot.Outbox;

namespace MythByte.UnitTests.DiscordBot;

public class RetryRulesTests
{
    [Theory]
    [InlineData(1, 10)]
    [InlineData(2, 20)]
    [InlineData(5, 160)]
    [InlineData(9, 2560)]
    [InlineData(10, 3600)]
    [InlineData(100, 3600)]
    public void DelayAfter_Attempts_DoublesUntilMax(int attempts, int expectedSeconds)
    {
        var delay = RetryRules.DelayAfter(attempts, TimeSpan.FromSeconds(10), TimeSpan.FromHours(1));

        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), delay);
    }

    [Fact]
    public void DelayAfter_ZeroAttempts_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RetryRules.DelayAfter(0, TimeSpan.FromSeconds(10), TimeSpan.FromHours(1)));
    }
}
