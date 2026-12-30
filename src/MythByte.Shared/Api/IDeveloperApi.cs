using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Backups;

namespace MythByte.Shared.Api;

public interface IDeveloperApi
{
    AccountResponse? Account { get; }
    string? Token { get; }
    Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request);
    void SignOut();
    Task<ApiResponse<AccountResponse>> SetRoleAsync(string username, AccountRole role);
    Task<ApiResponse<List<WorldDocumentSummary>>> ListAsync(WorldDocumentType type, bool deleted = false);
    Task<ApiResponse<WorldDocumentResponse>> GetAsync(WorldDocumentType type, Guid id);
    Task<ApiResponse<WorldDocumentSummary>> CreateAsync(WorldDocumentType type, CreateWorldDocumentRequest request);
    Task<ApiResponse<WorldDocumentSummary>> RenameAsync(WorldDocumentType type, Guid id, RenameWorldDocumentRequest request);
    Task<ApiResponse<bool>> DeleteAsync(WorldDocumentType type, Guid id);
    Task<ApiResponse<WorldDocumentSummary>> RestoreAsync(WorldDocumentType type, Guid id);
    Task<ApiResponse<List<WorldBackupSummary>>> ListBackupsAsync();
    Task<ApiResponse<WorldBackupResponse>> GetBackupAsync(Guid id);
    Task<ApiResponse<WorldBackupDocumentResponse>> GetBackupDocumentAsync(Guid id, Guid documentId);
    Task<ApiResponse<byte[]>> DownloadBackupAsync(Guid id);
    Task<ApiResponse<WorldBackupSummary>> CreateBackupAsync(CreateWorldBackupRequest request);
    Task<ApiResponse<bool>> RestoreBackupAsync(Guid id);
    Task<ApiResponse<WorldDocumentSummary>> RestoreBackupDocumentAsync(Guid id, Guid documentId);
    Task<ApiResponse<bool>> DeleteBackupAsync(Guid id);
}
