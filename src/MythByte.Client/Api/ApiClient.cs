using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MythByte.Client.Session;
using MythByte.Shared.Accounts;
using MythByte.Shared.BugReports;
using MythByte.Shared.Responses;

namespace MythByte.Client.Api;

public class ApiClient(HttpClient http, IAuthSession session) : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/register", request);

    public Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", request);

    public Task<ApiResponse<AccountResponse>> GetAccountAsync() =>
        SendAsync<AccountResponse>(HttpMethod.Get, "api/auth/me");

    public Task<ApiResponse<bool>> CreateBugReportAsync(CreateBugReportRequest request) =>
        SendAsync<bool>(HttpMethod.Post, "api/bug-reports", request);

    private async Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            if (body is not null)
                request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);
            if (session.Token is not null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);

            using var response = await http.SendAsync(request).ConfigureAwait(false);

            return await ReadAsync<T>(response).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            return ApiResponse<T>.Fail(ApiMessages.ServerUnreachable);
        }
        catch (TaskCanceledException)
        {
            return ApiResponse<T>.Fail(ApiMessages.ServerUnreachable);
        }
    }

    private static async Task<ApiResponse<T>> ReadAsync<T>(HttpResponseMessage response)
    {
        try
        {
            var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonOptions).ConfigureAwait(false);
            if (envelope is null)
                return Unexpected<T>(response);
            if (!envelope.Succeeded && string.IsNullOrWhiteSpace(envelope.Message) && string.IsNullOrWhiteSpace(envelope.MessageKey))
                return Unexpected<T>(response);
            if (envelope.Succeeded && envelope.Value is null)
                return Unexpected<T>(response);

            return envelope;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            return Unexpected<T>(response);
        }
    }

    private static ApiResponse<T> Unexpected<T>(HttpResponseMessage response) =>
        ApiResponse<T>.Fail(ApiMessages.UnexpectedStatus((int)response.StatusCode));
}
