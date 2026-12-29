using System.Security.Claims;

namespace MythByte.API.Security;

public static class CurrentUser
{
    public static Guid AccountId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
