using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Notes;

namespace MythByte.Shared.Api;

public class DeveloperApi(HttpClient http) : IDeveloperApi
{
    private const string NotesPath = "api/world/notes";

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

    public Task<ApiResponse<List<MapNoteResponse>>> ListNotesAsync() =>
        SendAsync<List<MapNoteResponse>>(HttpMethod.Get, NotesPath);

    public Task<ApiResponse<List<MapNoteTeammate>>> ListTeamAsync() =>
        SendAsync<List<MapNoteTeammate>>(HttpMethod.Get, NotesPath + "/team");

    public Task<ApiResponse<MapNoteResponse>> CreateNoteAsync(CreateMapNoteRequest request) =>
        SendAsync<MapNoteResponse>(HttpMethod.Post, NotesPath, request);

    public Task<ApiResponse<MapNoteResponse>> EditNoteAsync(Guid id, MapNoteTextRequest request) =>
        SendAsync<MapNoteResponse>(HttpMethod.Put, $"{NotesPath}/{id}/text", request);

    public Task<ApiResponse<MapNoteResponse>> MoveNoteAsync(Guid id, MapNoteArea area) =>
        SendAsync<MapNoteResponse>(HttpMethod.Put, $"{NotesPath}/{id}/area", area);

    public Task<ApiResponse<MapNoteResponse>> AssignNoteAsync(Guid id, AssignMapNoteRequest request) =>
        SendAsync<MapNoteResponse>(HttpMethod.Put, $"{NotesPath}/{id}/assignee", request);

    public Task<ApiResponse<MapNoteResponse>> ResolveNoteAsync(Guid id, ResolveMapNoteRequest request) =>
        SendAsync<MapNoteResponse>(HttpMethod.Put, $"{NotesPath}/{id}/resolved", request);

    public Task<ApiResponse<MapNoteResponse>> ReplyToNoteAsync(Guid id, MapNoteTextRequest request) =>
        SendAsync<MapNoteResponse>(HttpMethod.Post, $"{NotesPath}/{id}/replies", request);

    public Task<ApiResponse<bool>> DeleteNoteAsync(Guid id) =>
        SendAsync<bool>(HttpMethod.Delete, $"{NotesPath}/{id}");

    private Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string path, object? body = null) =>
        _sender.SendAsync<T>(method, path, Token, body);

    private static string PathOf(WorldDocumentType type) => $"api/world/{type.ToString().ToLowerInvariant()}";

    private static string PathOf(WorldDocumentType type, Guid id) => $"{PathOf(type)}/{id}";
}
