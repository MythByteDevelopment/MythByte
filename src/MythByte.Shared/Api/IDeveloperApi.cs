using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.History;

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
    Task<ApiResponse<WorldHistoryPage>> ListHistoryAsync(WorldDocumentType type, Guid id, WorldHistoryQuery query);
    Task<ApiResponse<List<WorldCellChange>>> GetHistoryAtAsync(WorldDocumentType type, Guid id, int x, int y, int? objectId);
    Task<ApiResponse<WorldBlame>> GetBlameAsync(WorldDocumentType type, Guid id);
    Task<ApiResponse<List<WorldDeletedObject>>> ListDeletedObjectsAsync(WorldDocumentType type, Guid id);
    Task<ApiResponse<WorldRevertPreview>> PreviewRevertAsync(WorldDocumentType type, Guid id, WorldRevertRequest request);
}
