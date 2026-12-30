using MythByte.Shared.World;
using MythByte.Shared.World.Backups;

namespace MythByte.Application.World.Backups;

public interface IWorldBackupService
{
    Task<List<WorldBackupSummary>> ListAsync();
    Task<WorldBackupResponse> GetAsync(Guid id);
    Task<WorldBackupDocumentResponse> GetDocumentAsync(Guid id, Guid documentId);
    Task<WorldBackupFile> DownloadAsync(Guid id);
    Task<WorldBackupSummary> CreateAsync(Guid userId, CreateWorldBackupRequest request);
    Task RestoreAsync(Guid userId, string userName, Guid id);
    Task<WorldDocumentSummary> RestoreDocumentAsync(Guid userId, string userName, Guid id, Guid documentId);
    Task DeleteAsync(Guid userId, Guid id);
    Task MakeDailyAsync(DateTime moment);
    Task DeleteExpiredAsync();
}
