using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure.Persistence;

namespace MythByte.Infrastructure.Repositories;

public class UserRepository(MythByteDbContext context) : Repository<User>(context), IUserRepository
{
    public Task<User?> GetByUsernameAsync(string username)
    {
        var normalized = username.ToLower();

        return Set.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Username.ToLower() == normalized);
    }

    public Task<User?> GetByEmailAsync(string email)
    {
        var normalized = email.ToLower();

        return Set.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Email.ToLower() == normalized);
    }
}
