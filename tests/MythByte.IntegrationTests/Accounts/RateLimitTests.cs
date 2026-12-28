using System.Net;
using System.Net.Http.Json;
using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;

namespace MythByte.IntegrationTests.Accounts;

public class RateLimitTests
{
    [Fact]
    public async Task Requests_OverPermitLimit_ReturnTooManyRequestsEnvelope()
    {
        using var factory = new AuthApiFactory { PermitLimit = 2 };
        using var client = factory.CreateClient();

        await client.GetAsync("/api/system/version");
        await client.GetAsync("/api/system/version");
        var response = await client.GetAsync("/api/system/version");
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.False(body!.Succeeded);
        Assert.Equal("Too many requests. Try again in a minute.", body.Message);
        Assert.Equal(ApiMessages.TooManyRequests.Key, body.MessageKey);
    }

    [Fact]
    public async Task Requests_WithDifferentForwardedIps_HaveSeparateLimits()
    {
        using var factory = new AuthApiFactory { PermitLimit = 1 };
        using var client = factory.CreateClient();

        var first = await SendFromAsync(client, "203.0.113.1");
        var firstAgain = await SendFromAsync(client, "203.0.113.1");
        var second = await SendFromAsync(client, "203.0.113.2");

        Assert.Equal(HttpStatusCode.OK, first);
        Assert.Equal(HttpStatusCode.TooManyRequests, firstAgain);
        Assert.Equal(HttpStatusCode.OK, second);
    }

    [Fact]
    public async Task Requests_WithSpoofedForwardedIp_AreLimitedByTheIpNginxAdded()
    {
        using var factory = new AuthApiFactory { PermitLimit = 1 };
        using var client = factory.CreateClient();

        var first = await SendFromAsync(client, "198.51.100.1, 203.0.113.1");
        var spoofed = await SendFromAsync(client, "198.51.100.2, 203.0.113.1");

        Assert.Equal(HttpStatusCode.OK, first);
        Assert.Equal(HttpStatusCode.TooManyRequests, spoofed);
    }

    [Fact]
    public async Task Login_OverIpLimit_ReturnsTooManyRequestsForThatIpOnly()
    {
        using var factory = new AuthApiFactory { LoginIpPermitLimit = 2 };
        using var client = factory.CreateClient();

        var first = await LoginFromAsync(client, "ghost1", "203.0.113.1");
        var second = await LoginFromAsync(client, "ghost2", "203.0.113.1");
        var third = await LoginFromAsync(client, "ghost3", "203.0.113.1");
        var otherIp = await LoginFromAsync(client, "ghost3", "203.0.113.2");
        var otherEndpoint = await SendFromAsync(client, "203.0.113.1");

        Assert.Equal(HttpStatusCode.Unauthorized, first);
        Assert.Equal(HttpStatusCode.Unauthorized, second);
        Assert.Equal(HttpStatusCode.TooManyRequests, third);
        Assert.Equal(HttpStatusCode.Unauthorized, otherIp);
        Assert.Equal(HttpStatusCode.OK, otherEndpoint);
    }

    private static async Task<HttpStatusCode> LoginFromAsync(HttpClient client, string login, string forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest { Login = login, Password = "Secret123" })
        };
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> SendFromAsync(HttpClient client, string forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/system/version");
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }
}
