using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.Domain.Repositories;

public interface IWorldBackupRepository
{
    Task<List<WorldBackupInfo>> ListAsync();
    Task<WorldBackupInfo?> GetInfoAsync(Guid id);
    Task<List<WorldBackupDocumentInfo>> ListDocumentsAsync(Guid id);
    Task<WorldBackupDocument?> FindDocumentAsync(Guid id, Guid documentId);
    Task<WorldBackup?> GetWithContentAsync(Guid id);
    Task<bool> HasDailySinceAsync(DateTime moment);
    Task<bool> HasChangesSinceNewestAsync();
    Task TakeAsync(WorldBackup backup);
    Task<bool> DeleteAsync(Guid id);
    Task<int> DeleteOlderAsync(DateTime? automaticBefore, DateTime? namedBefore);
    Task<bool> TryInTransactionAsync(Func<Task> work);
}

public record WorldBackupInfo(Guid Id, DateTime CreatedAt, WorldBackupReason Reason, string? Name, string? CreatorName, int DocumentCount);

public record WorldBackupDocumentInfo(Guid DocumentId, WorldDocumentKind Kind, string Name, int Version);
