using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Services;
using MythByte.Shared.Accounts;
using MythByte.Shared.Security;

namespace MythByte.Application.Accounts;

public static class AccountMapping
{
    public static AccountResponse ToAccountResponse(this User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        Role = user.Role.ToAccountRole()
    };

    public static AuthResponse ToAuthResponse(this User user, IssuedToken token) => new()
    {
        Token = token.Token,
        ExpiresAt = token.ExpiresAt,
        Account = user.ToAccountResponse()
    };

    public static AccountRole ToAccountRole(this UserRole role) => role switch
    {
        UserRole.Player => AccountRole.Player,
        UserRole.Moderator => AccountRole.Moderator,
        UserRole.Developer => AccountRole.Developer,
        UserRole.Admin => AccountRole.Admin,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    public static UserRole ToUserRole(this AccountRole role) => role switch
    {
        AccountRole.Player => UserRole.Player,
        AccountRole.Moderator => UserRole.Moderator,
        AccountRole.Developer => UserRole.Developer,
        AccountRole.Admin => UserRole.Admin,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    public static string ToRoleName(this UserRole role) => role switch
    {
        UserRole.Player => Roles.Player,
        UserRole.Moderator => Roles.Moderator,
        UserRole.Developer => Roles.Developer,
        UserRole.Admin => Roles.Admin,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };
}
