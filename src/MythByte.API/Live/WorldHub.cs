using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MythByte.API.Security;
using MythByte.Application.World.Live;
using MythByte.Application.World.Notes;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;
using MythByte.Shared.World.Live;

namespace MythByte.API.Live;

[Authorize(Roles = Permissions.Developer)]
public class WorldHub(ILiveWorld live, IMapNoteService notes) : Hub<ILiveEditor>
{
    public async Task<ApiResponse<LiveJoined>> Join(LiveJoinRequest request)
    {
        var user = new LiveUser(Context.ConnectionId, Context.User!.UserId(), Context.User!.UserName());
        var joined = await live.JoinAsync(user, request);

        return ApiResponse<LiveJoined>.Ok(joined with { Notes = await notes.ListAsync(joined.DocumentId) });
    }

    public async Task<ApiResponse<bool>> Leave()
    {
        await live.LeaveAsync(Context.ConnectionId);

        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> Edit(LiveBatch batch)
    {
        await live.EditAsync(Context.ConnectionId, batch);

        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> MoveCursor(LiveCursor cursor)
    {
        await live.MoveCursorAsync(Context.ConnectionId, cursor);

        return ApiResponse<bool>.Ok(true);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await live.LeaveAsync(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
