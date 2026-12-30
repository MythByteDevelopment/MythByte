using MythByte.Domain.Entities;

namespace MythByte.Domain.Repositories;

public interface IMapNoteRepository : IRepository<MapNote>
{
    Task<List<MapNoteInfo>> ListAsync(Guid? mapId);
    Task<MapNoteInfo?> GetInfoAsync(Guid id);
    Task<MapNote?> FindAsync(Guid id);
    void AddReply(MapNoteReply reply);
    void Remove(MapNote note);
    Task<bool> TrySaveAsync();
}

public record MapNoteInfo(
    Guid Id,
    Guid MapId,
    string MapName,
    int X,
    int Y,
    int Width,
    int Height,
    string Text,
    Guid AuthorId,
    string AuthorName,
    DateTime CreatedAt,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTime? ResolvedAt,
    string? ResolverName,
    int Version,
    List<MapNoteReplyInfo> Replies);

public record MapNoteReplyInfo(Guid Id, string Text, string AuthorName, DateTime CreatedAt);
