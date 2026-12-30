using MythByte.Shared.Accounts;

namespace MythByte.Shared.Security;

public static class Permissions
{
    public const string Player = Roles.Player + "," + Roles.Moderator + "," + Roles.Developer + "," + Roles.Admin;
    public const string Moderator = Roles.Moderator + "," + Roles.Admin;
    public const string Developer = Roles.Developer + "," + Roles.Admin;
    public const string Admin = Roles.Admin;

    public static bool Allows(string permission, AccountRole role) => permission.Split(',').Contains(role.ToString());
}
