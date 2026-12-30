using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.Domain.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByEmailAsync(string email);
    Task<List<User>> ListByRolesAsync(IReadOnlyList<UserRole> roles);
}
