using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MythByte.API.Security;
using MythByte.Application.World;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;
using MythByte.Shared.Validation;
using MythByte.Shared.World;

namespace MythByte.API.Controllers;

[ApiController]
[Route("api/world/{type}")]
[Authorize(Roles = Permissions.Developer)]
public class WorldDocumentsController(IWorldDocumentService documents) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<WorldDocumentSummary>>>> List(WorldDocumentType type, [FromQuery] bool deleted = false)
    {
        var response = await documents.ListAsync(type, deleted);

        return Ok(ApiResponse<List<WorldDocumentSummary>>.Ok(response));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<WorldDocumentResponse>>> Get(WorldDocumentType type, Guid id)
    {
        var response = await documents.GetAsync(type, id);

        return Ok(ApiResponse<WorldDocumentResponse>.Ok(response));
    }

    [RequestSizeLimit(FieldLimits.WorldDocumentRequestMaxBytes)]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<WorldDocumentSummary>>> Create(WorldDocumentType type, CreateWorldDocumentRequest request)
    {
        var response = await documents.CreateAsync(User.AccountId(), type, request);

        return Ok(ApiResponse<WorldDocumentSummary>.Ok(response, "Created."));
    }

    [RequestSizeLimit(FieldLimits.WorldDocumentRequestMaxBytes)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<WorldDocumentSummary>>> Save(WorldDocumentType type, Guid id, SaveWorldDocumentRequest request)
    {
        var response = await documents.SaveAsync(User.AccountId(), type, id, request);

        return Ok(ApiResponse<WorldDocumentSummary>.Ok(response, "Saved."));
    }

    [HttpPut("{id:guid}/name")]
    public async Task<ActionResult<ApiResponse<WorldDocumentSummary>>> Rename(WorldDocumentType type, Guid id, RenameWorldDocumentRequest request)
    {
        var response = await documents.RenameAsync(type, id, request);

        return Ok(ApiResponse<WorldDocumentSummary>.Ok(response, "Renamed."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(WorldDocumentType type, Guid id)
    {
        await documents.DeleteAsync(User.AccountId(), type, id);

        return Ok(ApiResponse<bool>.Ok(true, "Deleted."));
    }

    [HttpPost("{id:guid}/restore")]
    public async Task<ActionResult<ApiResponse<WorldDocumentSummary>>> Restore(WorldDocumentType type, Guid id)
    {
        var response = await documents.RestoreAsync(type, id);

        return Ok(ApiResponse<WorldDocumentSummary>.Ok(response, "Brought back."));
    }
}
