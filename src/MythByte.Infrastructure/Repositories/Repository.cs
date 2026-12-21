using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure.Persistence;

namespace MythByte.Infrastructure.Repositories;

public class Repository<T>(MythByteDbContext context) : IRepository<T> where T : Entity
{
    protected MythByteDbContext Context { get; } = context;

    protected DbSet<T> Set => Context.Set<T>();

    public Task<T?> GetByIdAsync(Guid id) => Set.FirstOrDefaultAsync(e => e.Id == id);

    public Task<List<T>> GetAllAsync() => Set.ToListAsync();

    public async Task AddAsync(T entity)
    {
        Set.Add(entity);
        await Context.SaveChangesAsync();
    }

    public async Task UpdateAsync(T entity)
    {
        Set.Update(entity);
        await Context.SaveChangesAsync();
    }

    public async Task DeleteAsync(T entity)
    {
        Set.Remove(entity);
        await Context.SaveChangesAsync();
    }
}
