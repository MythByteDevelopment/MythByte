using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.Domain.Repositories;

public interface IWorldDocumentRepository : IRepository<WorldDocument>
{
    Task<List<WorldDocumentInfo>> ListAsync(WorldDocumentKind kind, bool deleted);
    Task<WorldDocumentInfo?> GetInfoAsync(Guid id);
    Task<WorldDocumentInfo?> FindNameAsync(WorldDocumentKind kind, string name);
    Task<WorldDocument?> FindAsync(WorldDocumentKind kind, Guid id, bool deleted = false);
    Task<List<WorldDocument>> GetAllWithDeletedAsync();
    Task SaveAsync();
    Task<bool> TrySaveAsync();
    Task<bool> TryDeleteAsync(WorldDocument document);
}

public record WorldDocumentInfo(Guid Id, string Name, int Version, DateTime UpdatedAt, string? EditorName, bool IsDeleted);
