using System.Globalization;
using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.History;

namespace MythByte.Shared.Api;

public class DeveloperApi(HttpClient http) : IDeveloperApi
{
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

    public Task<ApiResponse<WorldHistoryPage>> ListHistoryAsync(WorldDocumentType type, Guid id, WorldHistoryQuery query) =>
        SendAsync<WorldHistoryPage>(HttpMethod.Get, HistoryPathOf(type, id) + QueryOf(
            ("changeId", query.ChangeId),
            ("userId", query.UserId),
            ("from", query.From?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)),
            ("to", query.To?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)),
            ("layer", query.Layer),
            ("objectId", query.ObjectId),
            ("x", query.X),
            ("y", query.Y),
            ("width", query.Width),
            ("height", query.Height),
            ("skip", query.Skip)));

    public Task<ApiResponse<List<WorldCellChange>>> GetHistoryAtAsync(WorldDocumentType type, Guid id, int x, int y, int? objectId) =>
        SendAsync<List<WorldCellChange>>(HttpMethod.Get, HistoryPathOf(type, id) + "/at" + QueryOf(("x", x), ("y", y), ("objectId", objectId)));

    public Task<ApiResponse<WorldBlame>> GetBlameAsync(WorldDocumentType type, Guid id) =>
        SendAsync<WorldBlame>(HttpMethod.Get, HistoryPathOf(type, id) + "/blame");

    public Task<ApiResponse<List<WorldDeletedObject>>> ListDeletedObjectsAsync(WorldDocumentType type, Guid id) =>
        SendAsync<List<WorldDeletedObject>>(HttpMethod.Get, HistoryPathOf(type, id) + "/deleted-objects");

    public Task<ApiResponse<WorldRevertPreview>> PreviewRevertAsync(WorldDocumentType type, Guid id, WorldRevertRequest request) =>
        SendAsync<WorldRevertPreview>(HttpMethod.Post, HistoryPathOf(type, id) + "/revert-preview", request);

    private Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string path, object? body = null) =>
        _sender.SendAsync<T>(method, path, Token, body);

    private static string PathOf(WorldDocumentType type) => $"api/world/{type.ToString().ToLowerInvariant()}";

    private static string PathOf(WorldDocumentType type, Guid id) => $"{PathOf(type)}/{id}";

    private static string HistoryPathOf(WorldDocumentType type, Guid id) => PathOf(type, id) + "/history";

    private static string QueryOf(params IEnumerable<(string Name, object? Value)> values) =>
        "?" + string.Join('&', values.Where(v => v.Value is not null).Select(v => $"{v.Name}={Uri.EscapeDataString(Convert.ToString(v.Value, CultureInfo.InvariantCulture)!)}"));
}
