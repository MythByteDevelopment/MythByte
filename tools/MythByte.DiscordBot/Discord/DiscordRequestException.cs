using System.Net;

namespace MythByte.DiscordBot.Discord;

public class DiscordRequestException(HttpStatusCode statusCode, string body, TimeSpan? retryAfter)
    : Exception($"Discord answered {(int)statusCode}: {body}")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public TimeSpan? RetryAfter { get; } = retryAfter;
}
