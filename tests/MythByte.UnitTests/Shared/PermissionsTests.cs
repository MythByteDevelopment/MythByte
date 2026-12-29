using MythByte.Shared.Accounts;
using MythByte.Shared.Security;

namespace MythByte.UnitTests.Shared;

public class PermissionsTests
{
    [Theory]
    [InlineData(Roles.Player)]
    [InlineData(Roles.Moderator)]
    [InlineData(Roles.Developer)]
    [InlineData(Roles.Admin)]
    public void Player_AnyRole_IsAllowed(string role)
    {
        var allowed = Permissions.Player.Split(',');

        Assert.Contains(role, allowed);
    }

    [Fact]
    public void Moderator_PlayerRole_IsNotAllowed()
    {
        var allowed = Permissions.Moderator.Split(',');

        Assert.DoesNotContain(Roles.Player, allowed);
    }

    [Theory]
    [InlineData(AccountRole.Player, false)]
    [InlineData(AccountRole.Moderator, false)]
    [InlineData(AccountRole.Developer, true)]
    [InlineData(AccountRole.Admin, true)]
    public void Allows_DeveloperPermission_OnlyDevelopersAndAdmins(AccountRole role, bool allowed)
    {
        Assert.Equal(allowed, Permissions.Allows(Permissions.Developer, role));
    }

    [Fact]
    public void Admin_OnlyAdminRole_IsAllowed()
    {
        var allowed = Permissions.Admin.Split(',');

        Assert.Equal(new[] { Roles.Admin }, allowed);
    }
}
