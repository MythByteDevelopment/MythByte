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
        Assert.Equal(AccountMessages.TooManyRequests, body.Message);
    }
}
