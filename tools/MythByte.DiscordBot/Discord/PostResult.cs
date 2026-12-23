namespace MythByte.DiscordBot.Discord;

public enum PostOutcome
{
    Posted,
    NotFound,
    Rejected,
    RateLimited,
    Unavailable
}

public record PostResult(PostOutcome Outcome, string? Error = null, TimeSpan? RetryAfter = null)
{
    public static readonly PostResult Posted = new(PostOutcome.Posted);
    public static readonly PostResult NotFound = new(PostOutcome.NotFound);
}
