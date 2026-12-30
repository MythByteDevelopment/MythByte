using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MythByte.API.Security;
using MythByte.Application.World.Backups;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;
using MythByte.Shared.World;
using MythByte.Shared.World.Backups;

namespace MythByte.API.Controllers;

[ApiController]
[Route("api/world/backups")]
[Authorize(Roles = Permissions.Developer)]
public class WorldBackupsController(IWorldBackupService backups) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<WorldBackupSummary>>>> List()
    {
        var response = await backups.ListAsync();

        return Ok(ApiResponse<List<WorldBackupSummary>>.Ok(response));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<WorldBackupResponse>>> Get(Guid id)
    {
        var response = await backups.GetAsync(id);

        return Ok(ApiResponse<WorldBackupResponse>.Ok(response));
    }

    [HttpGet("{id:guid}/documents/{documentId:guid}")]
    public async Task<ActionResult<ApiResponse<WorldBackupDocumentResponse>>> GetDocument(Guid id, Guid documentId)
    {
        var response = await backups.GetDocumentAsync(id, documentId);

        return Ok(ApiResponse<WorldBackupDocumentResponse>.Ok(response));
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var file = await backups.DownloadAsync(id);

        return File(file.Content, "application/zip", file.Name);
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<WorldBackupSummary>>> Create(CreateWorldBackupRequest request)
    {
        var response = await backups.CreateAsync(User.UserId(), request);

        return Ok(ApiResponse<WorldBackupSummary>.Ok(response, "Backup made."));
    }

    [HttpPost("{id:guid}/restore")]
    public async Task<ActionResult<ApiResponse<bool>>> Restore(Guid id)
    {
        await backups.RestoreAsync(User.UserId(), User.UserName(), id);

        return Ok(ApiResponse<bool>.Ok(true, "Restored."));
    }

    [HttpPost("{id:guid}/documents/{documentId:guid}/restore")]
    public async Task<ActionResult<ApiResponse<WorldDocumentSummary>>> RestoreDocument(Guid id, Guid documentId)
    {
        var response = await backups.RestoreDocumentAsync(User.UserId(), User.UserName(), id, documentId);

        return Ok(ApiResponse<WorldDocumentSummary>.Ok(response, "Restored."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
    {
        await backups.DeleteAsync(User.UserId(), id);

        return Ok(ApiResponse<bool>.Ok(true, "Deleted."));
    }
}
