using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Infrastructure.Security;

namespace MythByte.Infrastructure.Seeding;

public static class UserSeeder
{
    public const string DemoPassword = "Demo1234";

    public static readonly Guid PlayerId = new("5a1c2f0e-0000-4000-8000-000000000001");
    public static readonly Guid ModeratorId = new("5a1c2f0e-0000-4000-8000-000000000002");
    public static readonly Guid AdminId = new("5a1c2f0e-0000-4000-8000-000000000003");
    public static readonly Guid DeveloperId = new("5a1c2f0e-0000-4000-8000-000000000004");

    public static bool SeedUsers(this DbContext context) => context.SeedIfEmpty(Rows);

    public static Task<bool> SeedUsersAsync(this DbContext context, CancellationToken cancellationToken) =>
        context.SeedIfEmptyAsync(Rows, cancellationToken);

    private static IEnumerable<User> Rows()
    {
        var hash = new BCryptPassword().Hash(DemoPassword);

        yield return Row(PlayerId, "player", UserRole.Player, hash);
        yield return Row(ModeratorId, "moderator", UserRole.Moderator, hash);
        yield return Row(AdminId, "admin", UserRole.Admin, hash);
        yield return Row(DeveloperId, "developer", UserRole.Developer, hash);
    }

    private static User Row(Guid id, string username, UserRole role, string hash) => new()
    {
        Id = id,
        Username = username,
        Email = $"{username}@example.com",
        HashedPassword = hash,
        Role = role
    };
}
