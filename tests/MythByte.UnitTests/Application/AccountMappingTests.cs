using MythByte.Application.Accounts;
using MythByte.Domain.Enums;
using MythByte.Shared.Accounts;
using MythByte.Shared.Security;

namespace MythByte.UnitTests.Application;

public class AccountMappingTests
{
    [Theory]
    [InlineData(UserRole.Player, AccountRole.Player, Roles.Player)]
    [InlineData(UserRole.Moderator, AccountRole.Moderator, Roles.Moderator)]
    [InlineData(UserRole.Developer, AccountRole.Developer, Roles.Developer)]
    [InlineData(UserRole.Admin, AccountRole.Admin, Roles.Admin)]
    public void Conversions_EveryRole_MapBothWaysAndToRoleName(UserRole role, AccountRole accountRole, string roleName)
    {
        Assert.Equal(accountRole, role.ToAccountRole());
        Assert.Equal(role, accountRole.ToUserRole());
        Assert.Equal(roleName, role.ToRoleName());
    }

    [Fact]
    public void ToAccountRole_UnknownRole_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((UserRole)99).ToAccountRole());
    }

    [Fact]
    public void ToUserRole_UnknownRole_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((AccountRole)99).ToUserRole());
    }
}
