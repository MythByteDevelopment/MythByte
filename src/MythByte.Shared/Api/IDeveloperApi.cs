using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.World;

namespace MythByte.Shared.Api;

public interface IDeveloperApi
{
    AccountResponse? Account { get; }
    Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request);
    void SignOut();
    Task<ApiResponse<AccountResponse>> SetRoleAsync(string username, AccountRole role);
    Task<ApiResponse<List<WorldDocumentSummary>>> ListAsync(WorldDocumentType type, bool deleted = false);
    Task<ApiResponse<WorldDocumentResponse>> GetAsync(WorldDocumentType type, Guid id);
    Task<ApiResponse<WorldDocumentSummary>> CreateAsync(WorldDocumentType type, CreateWorldDocumentRequest request);
    Task<ApiResponse<WorldDocumentSummary>> SaveAsync(WorldDocumentType type, Guid id, SaveWorldDocumentRequest request);
    Task<ApiResponse<WorldDocumentSummary>> RenameAsync(WorldDocumentType type, Guid id, RenameWorldDocumentRequest request);
    Task<ApiResponse<bool>> DeleteAsync(WorldDocumentType type, Guid id);
    Task<ApiResponse<WorldDocumentSummary>> RestoreAsync(WorldDocumentType type, Guid id);
}
