using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MythByte.Application.World.History;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;
using MythByte.Shared.World;
using MythByte.Shared.World.History;

namespace MythByte.API.Controllers;

[ApiController]
[Route("api/world/{type}/{id:guid}/history")]
[Authorize(Roles = Permissions.Developer)]
[DisableRateLimiting]
public class WorldHistoryController(IWorldHistoryService history) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<WorldHistoryPage>>> List(WorldDocumentType type, Guid id, [FromQuery] WorldHistoryQuery query)
    {
        var response = await history.ListAsync(type, id, query);

        return Ok(ApiResponse<WorldHistoryPage>.Ok(response));
    }

    [HttpGet("at")]
    public async Task<ActionResult<ApiResponse<List<WorldCellChange>>>> At(WorldDocumentType type, Guid id, [FromQuery] int x, [FromQuery] int y, [FromQuery] int? objectId = null)
    {
        var response = await history.AtAsync(type, id, x, y, objectId);

        return Ok(ApiResponse<List<WorldCellChange>>.Ok(response));
    }

    [HttpGet("blame")]
    public async Task<ActionResult<ApiResponse<WorldBlame>>> Blame(WorldDocumentType type, Guid id)
    {
        var response = await history.BlameAsync(type, id);

        return Ok(ApiResponse<WorldBlame>.Ok(response));
    }

    [HttpGet("deleted-objects")]
    public async Task<ActionResult<ApiResponse<List<WorldDeletedObject>>>> DeletedObjects(WorldDocumentType type, Guid id)
    {
        var response = await history.DeletedObjectsAsync(type, id);

        return Ok(ApiResponse<List<WorldDeletedObject>>.Ok(response));
    }

    [HttpPost("revert-preview")]
    public async Task<ActionResult<ApiResponse<WorldRevertPreview>>> PreviewRevert(WorldDocumentType type, Guid id, WorldRevertRequest request)
    {
        var response = await history.PreviewRevertAsync(type, id, request);

        return Ok(ApiResponse<WorldRevertPreview>.Ok(response));
    }
}
