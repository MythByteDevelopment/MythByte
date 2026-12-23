namespace MythByte.DiscordBot.Outbox;

public static class RetryRules
{
    public static TimeSpan DelayAfter(int attempts, TimeSpan first, TimeSpan max)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(attempts, 1);

        var seconds = first.TotalSeconds * Math.Pow(2, attempts - 1);

        return seconds >= max.TotalSeconds ? max : TimeSpan.FromSeconds(seconds);
    }
}
