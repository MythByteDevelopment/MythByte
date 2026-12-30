using MythByte.Shared.World;
using MythByte.Shared.World.History;

namespace MythByte.Application.World.History;

public interface IWorldHistoryService
{
    Task<WorldHistoryPage> ListAsync(WorldDocumentType type, Guid id, WorldHistoryQuery query);
    Task<List<WorldCellChange>> AtAsync(WorldDocumentType type, Guid id, int x, int y, int? objectId);
    Task<WorldBlame> BlameAsync(WorldDocumentType type, Guid id);
    Task<List<WorldDeletedObject>> DeletedObjectsAsync(WorldDocumentType type, Guid id);
    Task<WorldRevertPreview> PreviewRevertAsync(WorldDocumentType type, Guid id, WorldRevertRequest request);
}
