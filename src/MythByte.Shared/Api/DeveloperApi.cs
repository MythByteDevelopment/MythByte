using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Backups;

namespace MythByte.Shared.Api;

public class DeveloperApi(HttpClient http) : IDeveloperApi
{
    private const string BackupsPath = "api/world/backups";

    private readonly ApiSender _sender = new(http);

    public AccountResponse? Account { get; private set; }
    public string? Token { get; private set; }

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
            Token = login.Token;
            Account = login.Account;
        }

        return response;
    }

    public void SignOut()
    {
        Token = null;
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

    public Task<ApiResponse<WorldDocumentSummary>> RenameAsync(WorldDocumentType type, Guid id, RenameWorldDocumentRequest request) =>
        SendAsync<WorldDocumentSummary>(HttpMethod.Put, PathOf(type, id) + "/name", request);

    public Task<ApiResponse<bool>> DeleteAsync(WorldDocumentType type, Guid id) =>
        SendAsync<bool>(HttpMethod.Delete, PathOf(type, id));

    public Task<ApiResponse<WorldDocumentSummary>> RestoreAsync(WorldDocumentType type, Guid id) =>
        SendAsync<WorldDocumentSummary>(HttpMethod.Post, PathOf(type, id) + "/restore");

    public Task<ApiResponse<List<WorldBackupSummary>>> ListBackupsAsync() =>
        SendAsync<List<WorldBackupSummary>>(HttpMethod.Get, BackupsPath);

    public Task<ApiResponse<WorldBackupResponse>> GetBackupAsync(Guid id) =>
        SendAsync<WorldBackupResponse>(HttpMethod.Get, $"{BackupsPath}/{id}");

    public Task<ApiResponse<WorldBackupDocumentResponse>> GetBackupDocumentAsync(Guid id, Guid documentId) =>
        SendAsync<WorldBackupDocumentResponse>(HttpMethod.Get, $"{BackupsPath}/{id}/documents/{documentId}");

    public Task<ApiResponse<byte[]>> DownloadBackupAsync(Guid id) =>
        _sender.DownloadAsync($"{BackupsPath}/{id}/download", Token);

    public Task<ApiResponse<WorldBackupSummary>> CreateBackupAsync(CreateWorldBackupRequest request) =>
        SendAsync<WorldBackupSummary>(HttpMethod.Post, BackupsPath, request);

    public Task<ApiResponse<bool>> RestoreBackupAsync(Guid id) =>
        SendAsync<bool>(HttpMethod.Post, $"{BackupsPath}/{id}/restore");

    public Task<ApiResponse<WorldDocumentSummary>> RestoreBackupDocumentAsync(Guid id, Guid documentId) =>
        SendAsync<WorldDocumentSummary>(HttpMethod.Post, $"{BackupsPath}/{id}/documents/{documentId}/restore");

    public Task<ApiResponse<bool>> DeleteBackupAsync(Guid id) =>
        SendAsync<bool>(HttpMethod.Delete, $"{BackupsPath}/{id}");

    private Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string path, object? body = null) =>
        _sender.SendAsync<T>(method, path, Token, body);

    private static string PathOf(WorldDocumentType type) => $"api/world/{type.ToString().ToLowerInvariant()}";

    private static string PathOf(WorldDocumentType type, Guid id) => $"{PathOf(type)}/{id}";
}
