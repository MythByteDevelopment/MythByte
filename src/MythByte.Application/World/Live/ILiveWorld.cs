using MythByte.Application.World.Backups;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;

namespace MythByte.Application.World.Live;

public interface ILiveWorld
{
    Task<LiveJoined> JoinAsync(LiveUser user, LiveJoinRequest request);
    Task LeaveAsync(string connectionId);
    Task EditAsync(string connectionId, LiveBatch batch);
    Task MoveCursorAsync(string connectionId, LiveCursor cursor);
    Task SaveAsync(Guid documentId);
    Task RenameAsync(Guid documentId, Func<Task<string>> rename, string by);
    Task DeleteAsync(Guid documentId, Func<Task> delete, string by);
    Task SaveAllAsync();
    Task RestoreAsync(Guid? documentId, Func<Task<WorldRestore>> restore, string by);
    Task SaveChangesAsync(bool unloadIdle = true);
}
