using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MythByte.Application.Accounts;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Accounts;

namespace MythByte.UnitTests.Application;

public class AccountServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly User _user = new() { Id = Guid.NewGuid(), Username = "mira", Email = "mira@example.com", HashedPassword = "hashed" };
    private readonly AccountService _sut;

    public AccountServiceTests()
    {
        _sut = new AccountService(_users.Object, NullLogger<AccountService>.Instance);
        _users.Setup(u => u.GetByUsernameAsync("mira")).ReturnsAsync(_user);
    }

    [Fact]
    public async Task SetRoleAsync_OtherAccount_SavesRole()
    {
        var result = await _sut.SetRoleAsync(Guid.NewGuid(), " mira ", new SetRoleRequest { Role = AccountRole.Developer });

        Assert.Equal(AccountRole.Developer, result.Role);
        Assert.Equal(UserRole.Developer, _user.Role);
        _users.Verify(u => u.UpdateAsync(_user), Times.Once);
    }

    [Fact]
    public async Task SetRoleAsync_OwnAccount_ThrowsAndSavesNothing()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.SetRoleAsync(_user.Id, "mira", new SetRoleRequest { Role = AccountRole.Player }));

        _users.Verify(u => u.UpdateAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task SetRoleAsync_DeletedAccount_ThrowsNotFound()
    {
        _user.DeletedAt = DateTime.UtcNow;

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.SetRoleAsync(Guid.NewGuid(), "mira", new SetRoleRequest { Role = AccountRole.Developer }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData((AccountRole)99)]
    public async Task SetRoleAsync_InvalidRole_ThrowsArgumentException(AccountRole? role)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.SetRoleAsync(Guid.NewGuid(), "mira", new SetRoleRequest { Role = role }));
    }
}
