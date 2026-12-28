using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MythByte.API.Security;
using MythByte.Application.Accounts;
using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;

namespace MythByte.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register(RegisterRequest request)
    {
        var response = await auth.RegisterAsync(request);

        return Ok(ApiResponse<AuthResponse>.Ok(response, "Account created."));
    }

    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(LoginRequest request)
    {
        var response = await auth.LoginAsync(request);

        return Ok(ApiResponse<AuthResponse>.Ok(response));
    }

    [Authorize(Roles = Permissions.Player)]
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<AccountResponse>>> Me()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var response = await auth.GetAccountAsync(userId);

        return Ok(ApiResponse<AccountResponse>.Ok(response));
    }
}
