using MythByte.Domain.Entities;
using MythByte.Infrastructure.Repositories;
using MythByte.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MythByte.IntegrationTests.Accounts;

public class UserRepositoryTests : IDisposable
{
    private readonly TestDbContext _context = TestDbContext.CreateSqlite(TimeProvider.System);
    private readonly UserRepository _sut;

    public UserRepositoryTests()
    {
        _sut = new UserRepository(_context);
    }

    public void Dispose() => _context.Dispose();

    private async Task<User> AddAsync(string username = "Mira", string email = "mira@example.com")
    {
        var user = new User { Username = username, Email = email, HashedPassword = "hashed" };
        await _sut.AddAsync(user);
        _context.ChangeTracker.Clear();
        return user;
    }

    [Fact]
    public async Task GetByUsernameAsync_OtherCase_ReturnsUser()
    {
        var user = await AddAsync();

        var result = await _sut.GetByUsernameAsync("mIRA");

        Assert.Equal(user.Id, result?.Id);
    }

    [Fact]
    public async Task GetByUsernameAsync_Unknown_ReturnsNull()
    {
        await AddAsync();

        var result = await _sut.GetByUsernameAsync("Ghost");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByEmailAsync_OtherCase_ReturnsUser()
    {
        var user = await AddAsync();

        var result = await _sut.GetByEmailAsync("MIRA@EXAMPLE.COM");

        Assert.Equal(user.Id, result?.Id);
    }

    [Fact]
    public async Task GetByEmailAsync_Unknown_ReturnsNull()
    {
        var result = await _sut.GetByEmailAsync("ghost@example.com");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByUsernameAsync_SoftDeletedUser_StillReturnsUserSoNameStaysTaken()
    {
        var user = await AddAsync();
        await _sut.DeleteAsync((await _sut.GetByIdAsync(user.Id))!);
        _context.ChangeTracker.Clear();

        var result = await _sut.GetByUsernameAsync("Mira");

        Assert.NotNull(result?.DeletedAt);
    }

    [Theory]
    [InlineData("MIRA", "other@example.com")]
    [InlineData("Other", "MIRA@example.com")]
    public async Task AddAsync_DuplicateInOtherCase_IsRejectedByUniqueIndex(string username, string email)
    {
        await AddAsync();

        await Assert.ThrowsAsync<DbUpdateException>(() => AddAsync(username, email));
    }

    [Fact]
    public async Task AddAsync_DuplicateUsername_IsRejectedByUniqueIndex()
    {
        await AddAsync();

        await Assert.ThrowsAsync<DbUpdateException>(() => AddAsync(email: "other@example.com"));
    }
}
