using System.Diagnostics.CodeAnalysis;
using MythByte.Shared.Responses;
using MythByte.Shared.World.Live;

namespace MythByte.MapEditor.Live;

public interface ILiveConnection
{
    bool TryRead([NotNullWhen(true)] out LiveEvent? next);
    Task<ApiResponse<LiveJoined>> JoinAsync(LiveJoinRequest request);
    Task<ApiResponse<bool>> EditAsync(LiveBatch batch);
    Task MoveCursorAsync(LiveCursor cursor);
    Task LeaveAsync();
    Task StopAsync();
}
