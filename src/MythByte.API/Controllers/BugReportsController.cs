using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MythByte.Application.BugReports;
using MythByte.Shared.BugReports;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;
using MythByte.Shared.Validation;

namespace MythByte.API.Controllers;

[ApiController]
[Route("api/bug-reports")]
public class BugReportsController(IBugReportService bugReports) : ControllerBase
{
    [Authorize(Roles = Permissions.Player)]
    [RequestSizeLimit(FieldLimits.BugReportRequestMaxBytes)]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<bool>>> Create(CreateBugReportRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var username = User.FindFirstValue(ClaimTypes.Name)!;
        await bugReports.CreateAsync(userId, username, request);

        return Ok(ApiResponse<bool>.Ok(true, "Bug report saved."));
    }
}
