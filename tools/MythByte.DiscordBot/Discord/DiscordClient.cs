using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MythByte.Application.Discord;
using MythByte.DiscordBot.Options;
using MythByte.Domain.Entities;

namespace MythByte.DiscordBot.Discord;

public class DiscordClient(HttpClient http, IOptions<DiscordBotOptions> options, ILogger<DiscordClient> logger) : IDiscordClient
{
    private const int RecentMessages = 100;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public Task<PostResult> PostAsync(string channelId, bool isForum, DiscordOutboxMessage message, CancellationToken cancellationToken)
    {
        return RunAsync(() => isForum
            ? PostToForumAsync(channelId, message, cancellationToken)
            : SendAsync($"channels/{channelId}/messages", message.ToPayload(), message, cancellationToken), cancellationToken);
    }

    public Task<PostResult> FindPostedAsync(string channelId, bool isForum, DiscordOutboxMessage message, CancellationToken cancellationToken)
    {
        return RunAsync(() => isForum
            ? FindInForumAsync(channelId, message, cancellationToken)
            : FindInChannelAsync(channelId, message, cancellationToken), cancellationToken);
    }

    private async Task<PostResult> PostToForumAsync(string channelId, DiscordOutboxMessage message, CancellationToken cancellationToken)
    {
        var tags = await FindTagIdsAsync(channelId, message, cancellationToken);

        return await SendAsync($"channels/{channelId}/threads", new DiscordForumPostPayload(message.ThreadName(), tags, message.ToPayload()), message, cancellationToken);
    }

    private async Task<IReadOnlyList<string>> FindTagIdsAsync(string channelId, DiscordOutboxMessage message, CancellationToken cancellationToken)
    {
        if (message.ForumTags.Count == 0)
            return [];

        var channel = await GetAsync<DiscordChannel>($"channels/{channelId}", cancellationToken);
        var ids = new List<string>();

        foreach (var name in message.ForumTags)
        {
            var tag = channel.AvailableTags?.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));

            if (tag is null)
                logger.LogWarning("Forum tag {Tag} does not exist in channel {ChannelKey}", name, message.ChannelKey);
            else
                ids.Add(tag.Id);
        }

        return ids;
    }

    private async Task<PostResult> FindInChannelAsync(string channelId, DiscordOutboxMessage message, CancellationToken cancellationToken)
    {
        var recent = await GetAsync<List<DiscordPostedMessage>>($"channels/{channelId}/messages?limit={RecentMessages}", cancellationToken);

        return recent.Any(m => HasReference(m, message)) ? PostResult.Posted : PostResult.NotFound;
    }

    private async Task<PostResult> FindInForumAsync(string channelId, DiscordOutboxMessage message, CancellationToken cancellationToken)
    {
        var active = await GetAsync<DiscordThreadList>($"guilds/{options.Value.GuildId}/threads/active", cancellationToken);
        var candidates = active.Threads?.Where(t => t.ParentId == channelId && t.Name == message.ThreadName()) ?? [];

        foreach (var thread in candidates)
        {
            try
            {
                if (HasReference(await GetAsync<DiscordPostedMessage>($"channels/{thread.Id}/messages/{thread.Id}", cancellationToken), message))
                    return PostResult.Posted;
            }
            catch (DiscordRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
            {
            }
        }

        return PostResult.NotFound;
    }

    private static bool HasReference(DiscordPostedMessage posted, DiscordOutboxMessage message)
    {
        return posted.Embeds?.Any(e => e.Footer?.Text == message.Reference()) ?? false;
    }

    private async Task<PostResult> SendAsync<T>(string path, T payload, DiscordOutboxMessage message, CancellationToken cancellationToken)
    {
        using var content = CreateContent(payload, message);
        using var response = await http.PostAsync(path, content, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        return PostResult.Posted;
    }

    private static HttpContent CreateContent<T>(T payload, DiscordOutboxMessage message)
    {
        var json = JsonContent.Create(payload, options: Json);

        if (message.Image is null || DiscordImages.FileNameOf(message.Image) is not { } fileName)
            return json;

        var image = new ByteArrayContent(message.Image);
        image.Headers.ContentType = new MediaTypeHeaderValue(fileName.EndsWith(".png") ? "image/png" : "image/jpeg");

        return new MultipartFormDataContent
        {
            { json, "payload_json" },
            { image, "files[0]", fileName }
        };
    }

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken) ?? throw new JsonException("Discord returned an empty response.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        throw new DiscordRequestException(response.StatusCode, body, response.StatusCode == HttpStatusCode.TooManyRequests ? RetryAfterOf(response, body) : null);
    }

    private static TimeSpan? RetryAfterOf(HttpResponseMessage response, string body)
    {
        try
        {
            if (JsonSerializer.Deserialize<DiscordRateLimit>(body, Json) is { RetryAfter: > 0 } limit)
                return TimeSpan.FromSeconds(limit.RetryAfter);
        }
        catch (JsonException)
        {
        }

        return response.Headers.RetryAfter?.Delta;
    }

    private static async Task<PostResult> RunAsync(Func<Task<PostResult>> action, CancellationToken cancellationToken)
    {
        try
        {
            return await action();
        }
        catch (DiscordRequestException exception)
        {
            var outcome = exception.StatusCode switch
            {
                HttpStatusCode.TooManyRequests => PostOutcome.RateLimited,
                HttpStatusCode.Unauthorized or >= HttpStatusCode.InternalServerError => PostOutcome.Unavailable,
                _ => PostOutcome.Rejected
            };

            return new PostResult(outcome, exception.Message, exception.RetryAfter);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or IOException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return new PostResult(PostOutcome.Unavailable, exception.Message);
        }
    }
}
