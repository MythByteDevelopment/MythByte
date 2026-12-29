using MythByte.Shared.World;

namespace MythByte.Application.World;

public interface IWorldDocumentService
{
    Task<List<WorldDocumentSummary>> ListAsync(WorldDocumentType type, bool deleted);
    Task<WorldDocumentResponse> GetAsync(WorldDocumentType type, Guid id);
    Task<WorldDocumentSummary> CreateAsync(Guid userId, WorldDocumentType type, CreateWorldDocumentRequest request);
    Task<WorldDocumentSummary> SaveAsync(Guid userId, WorldDocumentType type, Guid id, SaveWorldDocumentRequest request);
    Task<WorldDocumentSummary> RenameAsync(WorldDocumentType type, Guid id, RenameWorldDocumentRequest request);
    Task DeleteAsync(Guid userId, WorldDocumentType type, Guid id);
    Task<WorldDocumentSummary> RestoreAsync(WorldDocumentType type, Guid id);
}
