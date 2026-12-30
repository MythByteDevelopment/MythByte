using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Notes;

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
    Task<ApiResponse<List<MapNoteResponse>>> ListNotesAsync();
    Task<ApiResponse<List<MapNoteTeammate>>> ListTeamAsync();
    Task<ApiResponse<MapNoteResponse>> CreateNoteAsync(CreateMapNoteRequest request);
    Task<ApiResponse<MapNoteResponse>> EditNoteAsync(Guid id, MapNoteTextRequest request);
    Task<ApiResponse<MapNoteResponse>> MoveNoteAsync(Guid id, MapNoteArea area);
    Task<ApiResponse<MapNoteResponse>> AssignNoteAsync(Guid id, AssignMapNoteRequest request);
    Task<ApiResponse<MapNoteResponse>> ResolveNoteAsync(Guid id, ResolveMapNoteRequest request);
    Task<ApiResponse<MapNoteResponse>> ReplyToNoteAsync(Guid id, MapNoteTextRequest request);
    Task<ApiResponse<bool>> DeleteNoteAsync(Guid id);
}
