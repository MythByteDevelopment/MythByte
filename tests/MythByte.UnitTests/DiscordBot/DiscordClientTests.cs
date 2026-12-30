using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using MythByte.DiscordBot.Discord;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.UnitTests.DiscordBot;

public class DiscordClientTests
{
    private const string PostRoute = $"POST /api/v10/channels/{BotSamples.TextChannelId}/messages";
    private const string ThreadRoute = $"POST /api/v10/channels/{BotSamples.ForumChannelId}/threads";
    private const string RecentRoute = $"GET /api/v10/channels/{BotSamples.TextChannelId}/messages?limit=100";
    private const string ActiveRoute = $"GET /api/v10/guilds/{BotSamples.GuildId}/threads/active";

    private readonly StubDiscordHandler _handler = new();
    private readonly DiscordClient _sut;

    public DiscordClientTests()
    {
        _handler.Respond(PostRoute, """{"id":"1"}""");
        _handler.Respond(ThreadRoute, """{"id":"2"}""", HttpStatusCode.Created);
        _sut = new DiscordClient(new HttpClient(_handler) { BaseAddress = new Uri("https://discord.test/api/v10/") }, BotSamples.Options(), NullLogger<DiscordClient>.Instance);
    }

    private Task<PostResult> PostAsync(DiscordOutboxMessage message, bool isForum = false) =>
        _sut.PostAsync(isForum ? BotSamples.ForumChannelId : BotSamples.TextChannelId, isForum, message, CancellationToken.None);

    private Task<PostResult> FindAsync(DiscordOutboxMessage message, bool isForum = false) =>
        _sut.FindPostedAsync(isForum ? BotSamples.ForumChannelId : BotSamples.TextChannelId, isForum, message, CancellationToken.None);

    [Fact]
    public async Task PostAsync_TextChannel_SendsEmbedWithoutMentions()
    {
        var message = BotSamples.Message();
        message.Fields.Add(new DiscordOutboxField { Name = "Region", Value = "Forest", Inline = true });

        var result = await PostAsync(message);

        Assert.Equal(PostOutcome.Posted, result.Outcome);
        var body = JsonDocument.Parse(Assert.Single(_handler.Requests).Body).RootElement;
        var embed = body.GetProperty("embeds")[0];
        Assert.Equal("Rare companion", embed.GetProperty("title").GetString());
        Assert.Equal("A Mossling appeared.", embed.GetProperty("description").GetString());
        Assert.Equal("Forest", embed.GetProperty("fields")[0].GetProperty("value").GetString());
        Assert.Equal(message.Reference(), embed.GetProperty("footer").GetProperty("text").GetString());
        Assert.Equal("2026-12-23T11:59:00Z", embed.GetProperty("timestamp").GetString());
        Assert.Equal(0, body.GetProperty("allowed_mentions").GetProperty("parse").GetArrayLength());
    }

    [Fact]
    public async Task PostAsync_WithImage_SendsMultipartWithAttachment()
    {
        var message = BotSamples.Message();
        message.Image = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        await PostAsync(message);

        var request = Assert.Single(_handler.Requests);
        Assert.Equal("multipart/form-data", request.ContentType);
        Assert.Contains("payload_json", request.Body);
        Assert.Contains("attachment://image.png", request.Body);
        Assert.Contains("filename=image.png", request.Body);
    }

    [Fact]
    public async Task PostAsync_Forum_CreatesPostWithKnownTags()
    {
        _handler.Respond($"GET /api/v10/channels/{BotSamples.ForumChannelId}", """{"id":"1","available_tags":[{"id":"77","name":"Open"},{"id":"78","name":"Closed"}]}""");
        var message = BotSamples.Message(DiscordMessageType.BugReport);
        message.Title = new string('a', 150);
        message.ForumTags = ["open", "Missing"];

        var result = await PostAsync(message, isForum: true);

        Assert.Equal(PostOutcome.Posted, result.Outcome);
        var body = JsonDocument.Parse(_handler.Requests[^1].Body).RootElement;
        Assert.Equal(100, body.GetProperty("name").GetString()!.Length);
        Assert.Equal("77", Assert.Single(body.GetProperty("applied_tags").EnumerateArray()).GetString());
        Assert.Equal(message.Title, body.GetProperty("message").GetProperty("embeds")[0].GetProperty("title").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, PostOutcome.Rejected)]
    [InlineData(HttpStatusCode.Forbidden, PostOutcome.Rejected)]
    [InlineData(HttpStatusCode.Unauthorized, PostOutcome.Unavailable)]
    [InlineData(HttpStatusCode.BadGateway, PostOutcome.Unavailable)]
    public async Task PostAsync_ErrorStatus_ReturnsOutcomeWithError(HttpStatusCode status, PostOutcome expected)
    {
        _handler.Respond(PostRoute, """{"message":"nope"}""", status);

        var result = await PostAsync(BotSamples.Message());

        Assert.Equal(expected, result.Outcome);
        Assert.Contains("nope", result.Error);
    }

    [Fact]
    public async Task PostAsync_TooManyRequests_ReturnsRetryAfter()
    {
        _handler.Respond(PostRoute, """{"message":"slow down","retry_after":2.5}""", HttpStatusCode.TooManyRequests);

        var result = await PostAsync(BotSamples.Message());

        Assert.Equal(PostOutcome.RateLimited, result.Outcome);
        Assert.Equal(TimeSpan.FromSeconds(2.5), result.RetryAfter);
    }

    [Fact]
    public async Task PostAsync_NoConnectionOrTimeout_ReturnsUnavailable()
    {
        _handler.Throw(PostRoute, new HttpRequestException("Connection refused"));
        var refused = await PostAsync(BotSamples.Message());
        _handler.Throw(PostRoute, new TaskCanceledException("Timeout"));
        var timeout = await PostAsync(BotSamples.Message());

        Assert.Equal(PostOutcome.Unavailable, refused.Outcome);
        Assert.Equal(PostOutcome.Unavailable, timeout.Outcome);
    }

    [Fact]
    public async Task FindPostedAsync_TextChannel_MatchesReferenceInFooter()
    {
        var posted = BotSamples.Message();
        _handler.Respond(RecentRoute, $$$"""[{"id":"5","embeds":[]},{"id":"6","embeds":[{"title":"x","footer":{"text":"{{{posted.Reference()}}}"}}]}]""");

        Assert.Equal(PostOutcome.Posted, (await FindAsync(posted)).Outcome);
        Assert.Equal(PostOutcome.NotFound, (await FindAsync(BotSamples.Message())).Outcome);
    }

    [Fact]
    public async Task FindPostedAsync_Forum_ChecksStarterMessageOfPostsWithSameName()
    {
        var posted = BotSamples.Message(DiscordMessageType.BugReport);
        _handler.Respond(ActiveRoute, $$"""{"threads":[{"id":"10","name":"Rare companion","parent_id":"{{BotSamples.ForumChannelId}}"},{"id":"11","name":"Rare companion","parent_id":"{{BotSamples.ForumChannelId}}"},{"id":"12","name":"Rare companion","parent_id":"5"}]}""");
        _handler.Respond("GET /api/v10/channels/11/messages/11", $$$"""{"id":"11","embeds":[{"footer":{"text":"{{{posted.Reference()}}}"}}]}""");

        Assert.Equal(PostOutcome.Posted, (await FindAsync(posted, isForum: true)).Outcome);
        Assert.Equal(PostOutcome.NotFound, (await FindAsync(BotSamples.Message(DiscordMessageType.BugReport), isForum: true)).Outcome);
        Assert.DoesNotContain(_handler.Requests, r => r.Route.Contains("/channels/12/"));
    }

    [Fact]
    public void ToPayload_EveryMessageType_HasAColor()
    {
        foreach (var type in Enum.GetValues<DiscordMessageType>())
            Assert.NotNull(BotSamples.Message(type).ToPayload().Embeds[0].Color);
    }
}
