using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.World;

namespace MythByte.Shared.Api;

public class DeveloperApi(HttpClient http) : IDeveloperApi
{
    private readonly ApiSender _sender = new(http);
    private string? _token;

    public AccountResponse? Account { get; private set; }

    public static HttpClient CreateHttpClient(string baseUrl, TimeSpan timeout) => new()
    {
        BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/"),
        Timeout = timeout
    };

    public async Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request)
    {
        var response = await _sender.SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", null, request).ConfigureAwait(false);
        if (response is { Succeeded: true, Value: { } login })
        {
            _token = login.Token;
            Account = login.Account;
        }

        return response;
    }

    public void SignOut()
    {
        _token = null;
        Account = null;
    }

    public Task<ApiResponse<AccountResponse>> SetRoleAsync(string username, AccountRole role) =>
        SendAsync<AccountResponse>(HttpMethod.Put, $"api/accounts/{Uri.EscapeDataString(username)}/role", new SetRoleRequest { Role = role });

    public Task<ApiResponse<List<WorldDocumentSummary>>> ListAsync(WorldDocumentType type, bool deleted = false) =>
        SendAsync<List<WorldDocumentSummary>>(HttpMethod.Get, PathOf(type) + (deleted ? "?deleted=true" : string.Empty));

    public Task<ApiResponse<WorldDocumentResponse>> GetAsync(WorldDocumentType type, Guid id) =>
        SendAsync<WorldDocumentResponse>(HttpMethod.Get, PathOf(type, id));

    public Task<ApiResponse<WorldDocumentSummary>> CreateAsync(WorldDocumentType type, CreateWorldDocumentRequest request) =>
        SendAsync<WorldDocumentSummary>(HttpMethod.Post, PathOf(type), request);

    public Task<ApiResponse<WorldDocumentSummary>> SaveAsync(WorldDocumentType type, Guid id, SaveWorldDocumentRequest request) =>
        SendAsync<WorldDocumentSummary>(HttpMethod.Put, PathOf(type, id), request);

    public Task<ApiResponse<WorldDocumentSummary>> RenameAsync(WorldDocumentType type, Guid id, RenameWorldDocumentRequest request) =>
        SendAsync<WorldDocumentSummary>(HttpMethod.Put, PathOf(type, id) + "/name", request);

    public Task<ApiResponse<bool>> DeleteAsync(WorldDocumentType type, Guid id) =>
        SendAsync<bool>(HttpMethod.Delete, PathOf(type, id));

    public Task<ApiResponse<WorldDocumentSummary>> RestoreAsync(WorldDocumentType type, Guid id) =>
        SendAsync<WorldDocumentSummary>(HttpMethod.Post, PathOf(type, id) + "/restore");

    private Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string path, object? body = null) =>
        _sender.SendAsync<T>(method, path, _token, body);

    private static string PathOf(WorldDocumentType type) => $"api/world/{type.ToString().ToLowerInvariant()}";

    private static string PathOf(WorldDocumentType type, Guid id) => $"{PathOf(type)}/{id}";
}
