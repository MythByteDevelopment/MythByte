using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure.Persistence;
using MythByte.Infrastructure.Persistence.Configurations;

namespace MythByte.Infrastructure.Repositories;

public class UserRepository(MythByteDbContext context) : Repository<User>(context), IUserRepository
{
    public Task<User?> GetByUsernameAsync(string username)
    {
        var normalized = username.ToLowerInvariant();

        return Set.IgnoreQueryFilters().FirstOrDefaultAsync(u => EF.Property<string>(u, UserConfiguration.NormalizedUsername) == normalized);
    }

    public Task<User?> GetByEmailAsync(string email)
    {
        var normalized = email.ToLowerInvariant();

        return Set.IgnoreQueryFilters().FirstOrDefaultAsync(u => EF.Property<string>(u, UserConfiguration.NormalizedEmail) == normalized);
    }

    public Task<List<User>> ListByRolesAsync(IReadOnlyList<UserRole> roles) =>
        Set.Where(u => roles.Contains(u.Role)).OrderBy(u => u.Username).ToListAsync();
}
