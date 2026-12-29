using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MythByte.API.Security;
using MythByte.Application.Accounts;
using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;

namespace MythByte.API.Controllers;

[ApiController]
[Route("api/accounts")]
[Authorize(Roles = Permissions.Admin)]
public class AccountsController(IAccountService accounts) : ControllerBase
{
    [HttpPut("{username}/role")]
    public async Task<ActionResult<ApiResponse<AccountResponse>>> SetRole(string username, SetRoleRequest request)
    {
        var response = await accounts.SetRoleAsync(User.AccountId(), username, request);

        return Ok(ApiResponse<AccountResponse>.Ok(response, "Role changed."));
    }
}
