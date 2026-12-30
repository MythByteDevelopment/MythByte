using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MythByte.API.Security;
using MythByte.Application.World.Notes;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;
using MythByte.Shared.World.Notes;

namespace MythByte.API.Controllers;

[ApiController]
[Route("api/world/notes")]
[Authorize(Roles = Permissions.Developer)]
public class MapNotesController(IMapNoteService notes) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<MapNoteResponse>>>> List([FromQuery] Guid? mapId = null)
    {
        var response = await notes.ListAsync(mapId);

        return Ok(ApiResponse<List<MapNoteResponse>>.Ok(response));
    }

    [HttpGet("team")]
    public async Task<ActionResult<ApiResponse<List<MapNoteTeammate>>>> ListTeam()
    {
        var response = await notes.ListTeamAsync();

        return Ok(ApiResponse<List<MapNoteTeammate>>.Ok(response));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<MapNoteResponse>>> Create(CreateMapNoteRequest request)
    {
        var response = await notes.CreateAsync(User.UserId(), request);

        return Ok(ApiResponse<MapNoteResponse>.Ok(response, "Note placed."));
    }

    [HttpPut("{id:guid}/text")]
    public async Task<ActionResult<ApiResponse<MapNoteResponse>>> Edit(Guid id, MapNoteTextRequest request)
    {
        var response = await notes.EditAsync(id, request);

        return Ok(ApiResponse<MapNoteResponse>.Ok(response, "Note changed."));
    }

    [HttpPut("{id:guid}/area")]
    public async Task<ActionResult<ApiResponse<MapNoteResponse>>> Move(Guid id, MapNoteArea area)
    {
        var response = await notes.MoveAsync(id, area);

        return Ok(ApiResponse<MapNoteResponse>.Ok(response, "Note moved."));
    }

    [HttpPut("{id:guid}/assignee")]
    public async Task<ActionResult<ApiResponse<MapNoteResponse>>> Assign(Guid id, AssignMapNoteRequest request)
    {
        var response = await notes.AssignAsync(id, request);

        return Ok(ApiResponse<MapNoteResponse>.Ok(response, "Note assigned."));
    }

    [HttpPut("{id:guid}/resolved")]
    public async Task<ActionResult<ApiResponse<MapNoteResponse>>> Resolve(Guid id, ResolveMapNoteRequest request)
    {
        var response = await notes.ResolveAsync(User.UserId(), id, request);

        return Ok(ApiResponse<MapNoteResponse>.Ok(response, request.Resolved ? "Note resolved." : "Note opened again."));
    }

    [HttpPost("{id:guid}/replies")]
    public async Task<ActionResult<ApiResponse<MapNoteResponse>>> Reply(Guid id, MapNoteTextRequest request)
    {
        var response = await notes.ReplyAsync(User.UserId(), id, request);

        return Ok(ApiResponse<MapNoteResponse>.Ok(response, "Reply placed."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
    {
        await notes.DeleteAsync(id);

        return Ok(ApiResponse<bool>.Ok(true, "Note deleted."));
    }
}
