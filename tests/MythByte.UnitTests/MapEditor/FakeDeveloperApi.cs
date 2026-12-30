using MythByte.Application.World.History;
using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.History;

namespace MythByte.UnitTests.MapEditor;

public sealed class FakeDeveloperApi : IDeveloperApi
{
    public const string Password = "Demo1234";

    private readonly List<(WorldDocumentResponse Document, bool Deleted)> _documents = [];

    public AccountResponse? Account { get; private set; }
    public AccountRole Role { get; set; } = AccountRole.Developer;
    public TextMessage? Failure { get; set; }
    public TaskCompletionSource? Gate { get; set; }
    public Func<IWorldHistoryService>? History { get; set; }
    public Action<Guid>? Created { get; set; }
    public List<(string Username, AccountRole Role)> RoleChanges { get; } = [];
    public IEnumerable<WorldDocumentResponse> Documents => _documents.Where(d => !d.Deleted).Select(d => d.Document);

    public WorldDocumentResponse Document(string name) => Documents.Single(d => d.Name == name);

    public string? Token => Account is null ? null : "jwt";

    public void Store(Guid id, int version, string content) => Replace(id, Documents.Single(d => d.Id == id).Name, version, content, false, "dev");

    public Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request) => Answer(() =>
    {
        if (request.Password != Password)
            return ApiResponse<AuthResponse>.Fail(AccountMessages.InvalidCredentials);

        Account = new AccountResponse { Id = Guid.NewGuid(), Username = request.Login, Email = "dev@example.com", Role = Role };
        return ApiResponse<AuthResponse>.Ok(new AuthResponse { Token = "jwt", ExpiresAt = DateTime.UtcNow, Account = Account });
    });

    public void SignOut() => Account = null;

    public Task<ApiResponse<AccountResponse>> SetRoleAsync(string username, AccountRole role) => Answer(() =>
    {
        RoleChanges.Add((username, role));
        return ApiResponse<AccountResponse>.Ok(new AccountResponse { Id = Guid.NewGuid(), Username = username, Email = "x@example.com", Role = role });
    });

    public Task<ApiResponse<List<WorldDocumentSummary>>> ListAsync(WorldDocumentType type, bool deleted = false) =>
        Answer(() => ApiResponse<List<WorldDocumentSummary>>.Ok(_documents.Where(d => d.Deleted == deleted).Select(d => (WorldDocumentSummary)d.Document).ToList()));

    public Task<ApiResponse<WorldDocumentResponse>> GetAsync(WorldDocumentType type, Guid id) => Answer(() =>
        Documents.FirstOrDefault(d => d.Id == id) is { } document
            ? ApiResponse<WorldDocumentResponse>.Ok(document)
            : ApiResponse<WorldDocumentResponse>.Fail(WorldDocumentMessages.NotFound));

    public Task<ApiResponse<WorldDocumentSummary>> CreateAsync(WorldDocumentType type, CreateWorldDocumentRequest request) => Answer(() =>
        _documents.Any(d => d.Document.Name == request.Name)
            ? ApiResponse<WorldDocumentSummary>.Fail(WorldDocumentMessages.NameTaken(request.Name))
            : Create(request));

    public Task<ApiResponse<WorldDocumentSummary>> RenameAsync(WorldDocumentType type, Guid id, RenameWorldDocumentRequest request) => Answer(() =>
    {
        var document = Documents.Single(d => d.Id == id);
        return Replace(id, request.Name, document.Version, document.Content, false, "dev");
    });

    public Task<ApiResponse<bool>> DeleteAsync(WorldDocumentType type, Guid id) => Answer(() =>
    {
        var document = Documents.Single(d => d.Id == id);
        Replace(id, document.Name, document.Version, document.Content, true, "dev");
        return ApiResponse<bool>.Ok(true);
    });

    public Task<ApiResponse<WorldDocumentSummary>> RestoreAsync(WorldDocumentType type, Guid id) => Answer(() =>
    {
        var document = _documents.Single(d => d.Document.Id == id && d.Deleted).Document;
        return Replace(id, document.Name, document.Version, document.Content, false, "dev");
    });

    public Task<ApiResponse<WorldHistoryPage>> ListHistoryAsync(WorldDocumentType type, Guid id, WorldHistoryQuery query) => Ask(h => h.ListAsync(type, id, query));

    public Task<ApiResponse<List<WorldCellChange>>> GetHistoryAtAsync(WorldDocumentType type, Guid id, int x, int y, int? objectId) => Ask(h => h.AtAsync(type, id, x, y, objectId));

    public Task<ApiResponse<WorldBlame>> GetBlameAsync(WorldDocumentType type, Guid id) => Ask(h => h.BlameAsync(type, id));

    public Task<ApiResponse<List<WorldDeletedObject>>> ListDeletedObjectsAsync(WorldDocumentType type, Guid id) => Ask(h => h.DeletedObjectsAsync(type, id));

    public Task<ApiResponse<WorldRevertPreview>> PreviewRevertAsync(WorldDocumentType type, Guid id, WorldRevertRequest request) => Ask(h => h.PreviewRevertAsync(type, id, request));

    private async Task<ApiResponse<T>> Ask<T>(Func<IWorldHistoryService, Task<T>> ask)
    {
        try
        {
            return ApiResponse<T>.Ok(await ask(History!()));
        }
        catch (Exception exception) when (TextErrors.TextOf(exception) is { } text)
        {
            return ApiResponse<T>.Fail(text);
        }
    }

    private ApiResponse<WorldDocumentSummary> Create(CreateWorldDocumentRequest request)
    {
        var id = Guid.NewGuid();
        Created?.Invoke(id);
        return Replace(id, request.Name, 1, request.Content, false, "dev");
    }

    private ApiResponse<WorldDocumentSummary> Replace(Guid id, string name, int version, string content, bool deleted, string editor)
    {
        var document = new WorldDocumentResponse { Id = id, Name = name, Version = version, Content = content, UpdatedAt = DateTime.UtcNow, UpdatedBy = editor };
        _documents.RemoveAll(d => d.Document.Id == id);
        _documents.Add((document, deleted));
        return ApiResponse<WorldDocumentSummary>.Ok(document);
    }

    private async Task<ApiResponse<T>> Answer<T>(Func<ApiResponse<T>> answer)
    {
        if (Gate is not null)
            await Gate.Task;

        return Failure is null ? answer() : ApiResponse<T>.Fail(Failure);
    }
}
