using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure.Persistence;

namespace MythByte.Infrastructure.Repositories;

public class MapNoteRepository(MythByteDbContext context) : Repository<MapNote>(context), IMapNoteRepository
{
    public Task<List<MapNoteInfo>> ListAsync(Guid? mapId) =>
        Infos(n => mapId == null || n.MapId == mapId).ToListAsync();

    public Task<MapNoteInfo?> GetInfoAsync(Guid id) => Infos(n => n.Id == id).FirstOrDefaultAsync();

    public Task<MapNote?> FindAsync(Guid id) => Set.FirstOrDefaultAsync(n => n.Id == id && n.Map!.DeletedAt == null);

    public void AddReply(MapNoteReply reply) => Context.Add(reply);

    public void Remove(MapNote note) => Set.Remove(note);

    public async Task<bool> TrySaveAsync()
    {
        try
        {
            await Context.SaveChangesAsync();

            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            Context.ChangeTracker.Clear();

            return false;
        }
    }

    private IQueryable<MapNoteInfo> Infos(Expression<Func<MapNote, bool>> filter) =>
        Set.IgnoreQueryFilters()
            .Where(n => n.DeletedAt == null && n.Map!.DeletedAt == null)
            .Where(filter)
            .OrderByDescending(n => n.CreatedAt)
            .ThenBy(n => n.Id)
            .Select(n => new MapNoteInfo(
                n.Id,
                n.MapId,
                n.Map!.Name,
                n.X,
                n.Y,
                n.Width,
                n.Height,
                n.Text,
                n.AuthorId,
                n.Author!.Username,
                n.CreatedAt,
                n.AssigneeId,
                n.Assignee == null ? null : n.Assignee.Username,
                n.ResolvedAt,
                n.Resolver == null ? null : n.Resolver.Username,
                n.Version,
                n.Replies
                    .Where(r => r.DeletedAt == null)
                    .OrderBy(r => r.CreatedAt)
                    .ThenBy(r => r.Id)
                    .Select(r => new MapNoteReplyInfo(r.Id, r.Text, r.Author!.Username, r.CreatedAt))
                    .ToList()));
}
