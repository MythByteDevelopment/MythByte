using System.Security.Claims;

namespace MythByte.API.Security;

public static class CurrentUser
{
    public static Guid UserId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string UserName(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Name)!;
}
