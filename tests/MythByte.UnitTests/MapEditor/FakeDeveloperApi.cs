using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Notes;

namespace MythByte.UnitTests.MapEditor;

public sealed class FakeDeveloperApi : IDeveloperApi
{
    public const string Password = "Demo1234";

    private readonly List<(WorldDocumentResponse Document, bool Deleted)> _documents = [];

    public event Action<MapNoteResponse>? NoteChanged;
    public event Action<MapNoteResponse>? NoteDeleted;

    public AccountResponse? Account { get; private set; }
    public AccountRole Role { get; set; } = AccountRole.Developer;
    public TextMessage? Failure { get; set; }
    public TaskCompletionSource? Gate { get; set; }
    public List<(string Username, AccountRole Role)> RoleChanges { get; } = [];
    public IEnumerable<WorldDocumentResponse> Documents => _documents.Where(d => !d.Deleted).Select(d => d.Document);

    public List<MapNoteResponse> Notes { get; } = [];
    public List<MapNoteTeammate> Team { get; } = [new() { Id = Guid.NewGuid(), Username = "mira" }, new() { Id = Guid.NewGuid(), Username = "tom" }];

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
            : Replace(Guid.NewGuid(), request.Name, 1, request.Content, false, "dev"));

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

    public Task<ApiResponse<List<MapNoteResponse>>> ListNotesAsync() => Answer(() => ApiResponse<List<MapNoteResponse>>.Ok(Notes.ToList()));

    public Task<ApiResponse<List<MapNoteTeammate>>> ListTeamAsync() => Answer(() => ApiResponse<List<MapNoteTeammate>>.Ok(Team));

    public Task<ApiResponse<MapNoteResponse>> CreateNoteAsync(CreateMapNoteRequest request) => Answer(() => Save(new MapNoteResponse
    {
        Id = Guid.NewGuid(),
        MapId = request.MapId,
        MapName = Documents.Single(d => d.Id == request.MapId).Name,
        X = request.Area.X,
        Y = request.Area.Y,
        Width = request.Area.Width,
        Height = request.Area.Height,
        Text = request.Text,
        AuthorId = Account!.Id,
        Author = Account.Username,
        CreatedAt = DateTime.UtcNow,
        Version = 0
    }));

    public Task<ApiResponse<MapNoteResponse>> EditNoteAsync(Guid id, MapNoteTextRequest request) => ChangeNote(id, n => n with { Text = request.Text });

    public Task<ApiResponse<MapNoteResponse>> MoveNoteAsync(Guid id, MapNoteArea area) =>
        ChangeNote(id, n => n with { X = area.X, Y = area.Y, Width = area.Width, Height = area.Height });

    public Task<ApiResponse<MapNoteResponse>> AssignNoteAsync(Guid id, AssignMapNoteRequest request) =>
        ChangeNote(id, n => n with { AssigneeId = request.AccountId, Assignee = Team.FirstOrDefault(t => t.Id == request.AccountId)?.Username });

    public Task<ApiResponse<MapNoteResponse>> ResolveNoteAsync(Guid id, ResolveMapNoteRequest request) =>
        ChangeNote(id, n => n with { ResolvedAt = request.Resolved ? DateTime.UtcNow : null, ResolvedBy = request.Resolved ? Account!.Username : null });

    public Task<ApiResponse<MapNoteResponse>> ReplyToNoteAsync(Guid id, MapNoteTextRequest request) =>
        ChangeNote(id, n => n with { Replies = [.. n.Replies, new MapNoteReplyResponse { Id = Guid.NewGuid(), Text = request.Text, Author = Account!.Username, CreatedAt = DateTime.UtcNow }] });

    public Task<ApiResponse<bool>> DeleteNoteAsync(Guid id) => Answer(() =>
    {
        var note = Notes.Single(n => n.Id == id);
        Notes.Remove(note);
        NoteDeleted?.Invoke(note);
        return ApiResponse<bool>.Ok(true);
    });

    private Task<ApiResponse<MapNoteResponse>> ChangeNote(Guid id, Func<MapNoteResponse, MapNoteResponse> change) => Answer(() =>
        Notes.FirstOrDefault(n => n.Id == id) is { } note ? Save(change(note)) : ApiResponse<MapNoteResponse>.Fail(MapNoteMessages.NotFound));

    private ApiResponse<MapNoteResponse> Save(MapNoteResponse note)
    {
        var saved = note with { Version = note.Version + 1 };
        Notes.RemoveAll(n => n.Id == saved.Id);
        Notes.Add(saved);
        NoteChanged?.Invoke(saved);
        return ApiResponse<MapNoteResponse>.Ok(saved);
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
