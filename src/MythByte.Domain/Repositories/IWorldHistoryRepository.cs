using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.Domain.Repositories;

public interface IWorldHistoryRepository
{
    void Add(IEnumerable<WorldChange> changes, IEnumerable<WorldEdit> edits);
    Task<List<WorldChangeInfo>> ListAsync(Guid documentId, WorldHistoryFilter filter, int skip, int take);
    Task<List<WorldEditCount>> CountAsync(IReadOnlyList<Guid> changeIds);
    Task<List<WorldPersonInfo>> PeopleAsync(Guid documentId);
    Task<WorldChangeInfo?> GetCreatedAsync(Guid documentId);
    Task<List<WorldEditInfo>> AtAsync(Guid documentId, int x, int y, int? objectId, int take);
    Task<List<WorldEditInfo>> FromFirstMatchAsync(Guid documentId, WorldHistoryFilter filter);
    Task<List<WorldLastEdit>> NewestFirstAsync(Guid documentId);
    Task<List<WorldEditInfo>> DeletedObjectsAsync(Guid documentId, int take);
}

public sealed record WorldChangeInfo(Guid Id, Guid? UserId, string? UserName, DateTime At, WorldChangeKind Kind, int Sequence);

public sealed record WorldEditCount(Guid ChangeId, WorldEditKind Kind, string Name, int Count);

public sealed record WorldPersonInfo(Guid Id, string Name);

public sealed record WorldLastEdit(WorldEditKind Kind, int Number, int X, int Y, int Length, Guid? UserId);

public sealed record WorldEditInfo(
    WorldChangeInfo Change,
    WorldEditKind Kind,
    string Name,
    int Number,
    int X,
    int Y,
    int Length,
    int? FromX,
    int? FromY,
    string? Before,
    string? After);
