using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure.Persistence;

namespace MythByte.Infrastructure.Repositories;

public class WorldDocumentRepository(MythByteDbContext context) : Repository<WorldDocument>(context), IWorldDocumentRepository
{
    public Task<List<WorldDocumentInfo>> ListAsync(WorldDocumentKind kind, bool deleted) =>
        Infos(d => d.Kind == kind && d.DeletedAt.HasValue == deleted).ToListAsync();

    public Task<WorldDocumentInfo?> GetInfoAsync(Guid id) => Infos(d => d.Id == id).FirstOrDefaultAsync();

    public Task<WorldDocumentInfo?> FindNameAsync(WorldDocumentKind kind, string name) =>
        Infos(d => d.Kind == kind && d.Name == name).FirstOrDefaultAsync();

    public Task<WorldDocument?> FindAsync(WorldDocumentKind kind, Guid id, bool deleted = false) =>
        Set.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Kind == kind && d.Id == id && d.DeletedAt.HasValue == deleted);

    public Task<bool> ExistsAsync(WorldDocumentKind kind, Guid id) => Set.AnyAsync(d => d.Kind == kind && d.Id == id);

    public Task<string?> GetContentAsync(Guid id) => Set.Where(d => d.Id == id).Select(d => (string?)d.Content).FirstOrDefaultAsync();

    public async Task<bool> TrySaveAsync()
    {
        try
        {
            await Context.SaveChangesAsync();

            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public Task<bool> TryDeleteAsync(WorldDocument document)
    {
        Set.Remove(document);

        return TrySaveAsync();
    }

    private IQueryable<WorldDocumentInfo> Infos(System.Linq.Expressions.Expression<Func<WorldDocument, bool>> filter) =>
        Set.IgnoreQueryFilters()
            .Where(filter)
            .OrderBy(d => d.Name)
            .Select(d => new WorldDocumentInfo(d.Id, d.Name, d.Version, d.UpdatedAt, d.Editor == null ? null : d.Editor.Username, d.DeletedAt.HasValue));
}
