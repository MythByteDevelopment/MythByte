using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Enums;
using MythByte.Infrastructure.Security;
using MythByte.Infrastructure.Seeding;
using MythByte.IntegrationTests.Persistence;

namespace MythByte.IntegrationTests.Accounts;

public class UserSeederTests : IDisposable
{
    private readonly TestDbContext _context = TestDbContext.CreateSqlite(TimeProvider.System);

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task SeedAsync_EmptyDatabase_AddsDemoAccountPerRole()
    {
        await DatabaseSeeder.SeedAsync(_context, CancellationToken.None);

        var users = await _context.Users.OrderBy(u => u.Id).ToListAsync();

        Assert.Equal([UserRole.Player, UserRole.Moderator, UserRole.Admin, UserRole.Developer], users.Select(u => u.Role));
        Assert.Equal([UserSeeder.PlayerId, UserSeeder.ModeratorId, UserSeeder.AdminId, UserSeeder.DeveloperId], users.Select(u => u.Id));
        Assert.All(users, u => Assert.EndsWith("@example.com", u.Email));
        Assert.All(users, u => Assert.True(new BCryptPassword().Validate(UserSeeder.DemoPassword, u.HashedPassword)));
    }

    [Fact]
    public async Task SeedAsync_RunTwice_AddsUsersOnce()
    {
        await DatabaseSeeder.SeedAsync(_context, CancellationToken.None);
        await DatabaseSeeder.SeedAsync(_context, CancellationToken.None);

        Assert.Equal(4, await _context.Users.CountAsync());
    }
}
