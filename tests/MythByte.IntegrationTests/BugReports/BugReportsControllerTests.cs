using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Infrastructure.Persistence;
using MythByte.IntegrationTests.Accounts;
using MythByte.Shared.Accounts;
using MythByte.Shared.BugReports;
using MythByte.Shared.Responses;

namespace MythByte.IntegrationTests.BugReports;

public class BugReportsControllerTests : IDisposable
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly AuthApiFactory _factory = new();
    private readonly HttpClient _client;

    public BugReportsControllerTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task LogInAsync(string username = "Mira")
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Username = username, Email = $"{username}@example.com", Password = "Secret123" });
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(Json);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Value!.Token);
    }

    private async Task<(HttpStatusCode Status, ApiResponse<bool> Body)> SendAsync(string title = "Stuck in a wall")
    {
        var response = await _client.PostAsJsonAsync("/api/bug-reports", new CreateBugReportRequest
        {
            Title = title,
            Description = "I walked into the wall next to the pond.",
            Category = BugReportCategory.Graphics,
            Version = "1.2.3",
            Map = "start",
            PositionX = 12,
            PositionY = 8,
            Screenshot = Jpeg
        }, Json);

        return (response.StatusCode, (await response.Content.ReadFromJsonAsync<ApiResponse<bool>>(Json))!);
    }

    private async Task<List<DiscordOutboxMessage>> OutboxAsync()
    {
        using var scope = _factory.Services.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<MythByteDbContext>().DiscordOutbox.ToListAsync();
    }

    [Fact]
    public async Task Create_ValidReport_SavesPendingOutboxMessage()
    {
        await LogInAsync();

        var (status, body) = await SendAsync();
        var message = Assert.Single(await OutboxAsync());

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(body.Succeeded);
        Assert.Equal((DiscordMessageType.BugReport, "BugReport", DiscordOutboxStatus.Pending), (message.Type, message.ChannelKey, message.Status));
        Assert.Equal("Stuck in a wall", message.Title);
        Assert.Equal(
            [("Username", "Mira"), ("Category", "Graphics"), ("Version", "1.2.3"), ("Map", "start"), ("Position", "12, 8")],
            message.Fields.Select(f => (f.Name, f.Value)));
        Assert.Equal(["Open"], message.ForumTags);
        Assert.Equal(Jpeg, message.Image);
    }

    [Fact]
    public async Task Create_NotLoggedIn_ReturnsUnauthorizedEnvelope()
    {
        var (status, body) = await SendAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, status);
        Assert.Equal(ApiMessages.NotLoggedIn.Key, body.MessageKey);
        Assert.Empty(await OutboxAsync());
    }

    [Fact]
    public async Task Create_SecondReport_ReturnsTooManyRequestsEnvelope()
    {
        await LogInAsync();
        await SendAsync();

        var (status, body) = await SendAsync();

        Assert.Equal(HttpStatusCode.TooManyRequests, status);
        Assert.False(body.Succeeded);
        Assert.Equal("bug_report.too_soon", body.MessageKey);
        Assert.Equal("5", body.MessageArguments!["minutes"]);
        Assert.Single(await OutboxAsync());
    }

    [Fact]
    public async Task Create_OtherAccount_HasItsOwnLimit()
    {
        await LogInAsync();
        await SendAsync();
        await LogInAsync("Tom");

        var (status, _) = await SendAsync();

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(2, (await OutboxAsync()).Count);
    }

    [Fact]
    public async Task Create_InvalidReport_ReturnsBadRequestAndKeepsTheLimitFree()
    {
        await LogInAsync();

        var (invalid, body) = await SendAsync(title: "");
        var (valid, _) = await SendAsync();

        Assert.Equal(HttpStatusCode.BadRequest, invalid);
        Assert.Equal(BugReportMessages.TitleRequired.Key, body.MessageKey);
        Assert.Equal(HttpStatusCode.OK, valid);
    }

    [Fact]
    public async Task Create_UnknownCategory_ReturnsBadRequestEnvelope()
    {
        await LogInAsync();

        var response = await _client.PostAsync("/api/bug-reports", new StringContent("""{"title":"a","description":"b","category":"Nope","version":"1","map":"start"}""", Encoding.UTF8, "application/json"));
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<bool>>(Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ApiMessages.InvalidRequest.Key, body!.MessageKey);
    }
}
