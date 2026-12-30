using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Backups;

namespace MythByte.UnitTests.MapEditor;

public sealed class FakeDeveloperApi : IDeveloperApi
{
    public const string Password = "Demo1234";

    private readonly List<(WorldDocumentResponse Document, bool Deleted)> _documents = [];

    public List<(WorldBackupResponse Backup, List<WorldDocumentResponse> Documents)> Backups { get; } = [];
    public Action<Guid>? BackupRestored { get; set; }

    public AccountResponse? Account { get; private set; }
    public AccountRole Role { get; set; } = AccountRole.Developer;
    public TextMessage? Failure { get; set; }
    public TaskCompletionSource? Gate { get; set; }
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

    public Task<ApiResponse<List<WorldBackupSummary>>> ListBackupsAsync() => Answer(() =>
        ApiResponse<List<WorldBackupSummary>>.Ok(Backups.Select(b => (WorldBackupSummary)b.Backup).ToList()));

    public Task<ApiResponse<WorldBackupResponse>> GetBackupAsync(Guid id) => Answer(() => ApiResponse<WorldBackupResponse>.Ok(Backup(id).Backup));

    public Task<ApiResponse<WorldBackupDocumentResponse>> GetBackupDocumentAsync(Guid id, Guid documentId) => Answer(() =>
    {
        var document = Backup(id).Documents.Single(d => d.Id == documentId);
        return ApiResponse<WorldBackupDocumentResponse>.Ok(new WorldBackupDocumentResponse { Id = document.Id, Type = WorldDocumentType.Map, Name = document.Name, Version = document.Version, Content = document.Content });
    });

    public Task<ApiResponse<byte[]>> DownloadBackupAsync(Guid id) => Answer(() => ApiResponse<byte[]>.Ok([1, 2, 3]));

    public Task<ApiResponse<WorldBackupSummary>> CreateBackupAsync(CreateWorldBackupRequest request) => Answer(() =>
    {
        var documents = Documents.ToList();
        var backup = new WorldBackupResponse
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            Reason = WorldBackupType.Named,
            Name = request.Name,
            CreatedBy = "dev",
            DocumentCount = documents.Count,
            Documents = documents.Select(d => new WorldBackupDocumentSummary { Id = d.Id, Type = WorldDocumentType.Map, Name = d.Name, Version = d.Version }).ToList()
        };
        Backups.Add((backup, documents));
        return ApiResponse<WorldBackupSummary>.Ok(backup);
    });

    public Task<ApiResponse<bool>> RestoreBackupAsync(Guid id) => Answer(() =>
    {
        foreach (var document in Backup(id).Documents)
            BackupRestored?.Invoke(document.Id);
        return ApiResponse<bool>.Ok(true);
    });

    public Task<ApiResponse<WorldDocumentSummary>> RestoreBackupDocumentAsync(Guid id, Guid documentId) => Answer(() =>
    {
        BackupRestored?.Invoke(documentId);
        return ApiResponse<WorldDocumentSummary>.Ok(Documents.Single(d => d.Id == documentId));
    });

    public Task<ApiResponse<bool>> DeleteBackupAsync(Guid id) => Answer(() => ApiResponse<bool>.Ok(Backups.RemoveAll(b => b.Backup.Id == id) > 0));

    private (WorldBackupResponse Backup, List<WorldDocumentResponse> Documents) Backup(Guid id) => Backups.Single(b => b.Backup.Id == id);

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
