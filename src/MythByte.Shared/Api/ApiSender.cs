using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MythByte.Shared.Responses;

namespace MythByte.Shared.Api;

public class ApiSender(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string path, string? token, object? body = null) =>
        SendAsync(method, path, token, body, ReadAsync<T>);

    public Task<ApiResponse<byte[]>> DownloadAsync(string path, string? token) =>
        SendAsync(HttpMethod.Get, path, token, null, async response => response.IsSuccessStatusCode
            ? ApiResponse<byte[]>.Ok(await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false))
            : await ReadAsync<byte[]>(response).ConfigureAwait(false));

    private async Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string path, string? token, object? body, Func<HttpResponseMessage, Task<ApiResponse<T>>> read)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            if (body is not null)
                request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);
            if (token is not null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await http.SendAsync(request).ConfigureAwait(false);

            return await read(response).ConfigureAwait(false);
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
