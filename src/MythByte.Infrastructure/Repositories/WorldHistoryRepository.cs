using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure.Persistence;

namespace MythByte.Infrastructure.Repositories;

public class WorldHistoryRepository(MythByteDbContext context) : IWorldHistoryRepository
{
    public void Add(IEnumerable<WorldChange> changes, IEnumerable<WorldEdit> edits)
    {
        context.WorldChanges.AddRange(changes);
        context.WorldEdits.AddRange(edits);
    }

    public Task<List<WorldChangeInfo>> ListAsync(Guid documentId, WorldHistoryFilter filter, int skip, int take)
    {
        var changes = Filter(Changes(documentId), filter);
        if (filter.NeedsEdits)
        {
            var edits = Filter(Edits(documentId), filter);
            changes = changes.Where(c => edits.Any(e => e.ChangeId == c.Id));
        }

        return Infos(changes.OrderByDescending(c => c.Sequence).ThenByDescending(c => c.CreatedAt).ThenBy(c => c.Id).Skip(skip).Take(take)).ToListAsync();
    }

    public async Task<List<WorldEditCount>> CountAsync(IReadOnlyList<Guid> changeIds)
    {
        var edits = context.WorldEdits.IgnoreQueryFilters().AsNoTracking().Where(e => changeIds.Contains(e.ChangeId));
        var tiles = await edits
            .Where(e => e.Kind == WorldEditKind.Tile)
            .GroupBy(e => new { e.ChangeId, e.Name })
            .Select(g => new { g.Key.ChangeId, g.Key.Name, Count = g.Sum(e => e.Length) })
            .ToListAsync();
        var others = await edits
            .Where(e => e.Kind != WorldEditKind.Tile)
            .Select(e => new { e.ChangeId, e.Kind, e.Name, e.Number })
            .Distinct()
            .ToListAsync();

        return tiles
            .Select(t => new WorldEditCount(t.ChangeId, WorldEditKind.Tile, t.Name, t.Count))
            .Concat(others
                .GroupBy(o => (o.ChangeId, o.Kind))
                .Select(g => new WorldEditCount(g.Key.ChangeId, g.Key.Kind, string.Empty, g.Count())))
            .ToList();
    }

    public async Task<List<WorldPersonInfo>> PeopleAsync(Guid documentId)
    {
        var people = await Changes(documentId)
            .Where(c => c.User != null)
            .GroupBy(c => new { c.User!.Id, c.User.Username })
            .Select(g => new { g.Key.Id, g.Key.Username, First = g.Min(c => c.Sequence) })
            .ToListAsync();

        return people.OrderBy(p => p.First).ThenBy(p => p.Username, StringComparer.Ordinal).Select(p => new WorldPersonInfo(p.Id, p.Username)).ToList();
    }

    public Task<WorldChangeInfo?> GetCreatedAsync(Guid documentId) =>
        Infos(Changes(documentId).Where(c => c.Kind == WorldChangeKind.Created)).FirstOrDefaultAsync();

    public Task<List<WorldEditInfo>> AtAsync(Guid documentId, int x, int y, int? objectId, int take) =>
        Infos(Edits(documentId)
            .Where(e => (e.Kind == WorldEditKind.Tile && e.Y == y && e.X <= x && e.X + e.Length > x) || (e.Kind == WorldEditKind.Object && e.Number == objectId))
            .OrderByDescending(e => e.Sequence)
            .ThenByDescending(e => e.Id)
            .Take(take)).ToListAsync();

    public async Task<List<WorldEditInfo>> FromFirstMatchAsync(Guid documentId, WorldHistoryFilter filter)
    {
        var changes = Filter(Changes(documentId), filter);
        var first = await Filter(Edits(documentId), filter).Where(e => changes.Any(c => c.Id == e.ChangeId)).MinAsync(e => (int?)e.Sequence);
        if (first is null)
            return [];

        return await Infos(Edits(documentId).Where(e => e.Sequence >= first).OrderBy(e => e.Sequence).ThenBy(e => e.Id)).ToListAsync();
    }

    public Task<List<WorldLastEdit>> NewestFirstAsync(Guid documentId) =>
        Edits(documentId)
            .Where(e => e.Kind == WorldEditKind.Tile || e.Kind == WorldEditKind.Object)
            .OrderByDescending(e => e.Sequence)
            .ThenByDescending(e => e.Id)
            .Select(e => new WorldLastEdit(e.Kind, e.Number, e.X, e.Y, e.Length, e.Change!.UserId))
            .ToListAsync();

    public Task<List<WorldEditInfo>> DeletedObjectsAsync(Guid documentId, int take)
    {
        var edits = Edits(documentId).Where(e => e.Kind == WorldEditKind.Object);

        return Infos(edits
            .Where(e => e.After == null && !edits.Any(o => o.Number == e.Number && o.Sequence > e.Sequence))
            .OrderByDescending(e => e.Sequence)
            .ThenByDescending(e => e.Id)
            .Take(take)).ToListAsync();
    }

    private IQueryable<WorldChange> Changes(Guid documentId) =>
        context.WorldChanges.IgnoreQueryFilters().AsNoTracking().Where(c => c.DocumentId == documentId);

    private IQueryable<WorldEdit> Edits(Guid documentId) =>
        context.WorldEdits.IgnoreQueryFilters().AsNoTracking().Where(e => e.DocumentId == documentId);

    private static IQueryable<WorldChange> Filter(IQueryable<WorldChange> changes, WorldHistoryFilter filter)
    {
        if (filter.ChangeId is { } changeId)
            changes = changes.Where(c => c.Id == changeId);
        if (filter.UserId is { } userId)
            changes = changes.Where(c => c.UserId == userId);
        if (filter.From is { } from)
            changes = changes.Where(c => c.CreatedAt >= from);
        if (filter.To is { } to)
            changes = changes.Where(c => c.CreatedAt < to);

        return changes;
    }

    private static IQueryable<WorldEdit> Filter(IQueryable<WorldEdit> edits, WorldHistoryFilter filter)
    {
        if (filter.Kind is { } kind)
            edits = edits.Where(e => e.Kind == kind);
        if (filter.Layer is { } layer)
            edits = edits.Where(e => e.Name == layer);
        if (filter.ObjectId is { } objectId)
            edits = edits.Where(e => e.Kind == WorldEditKind.Object && e.Number == objectId);
        if (filter.Area is { } area)
        {
            var (left, top, right, bottom) = (area.X, area.Y, area.Right, area.Bottom);
            edits = edits.Where(e =>
                (e.Kind == WorldEditKind.Tile && e.Y >= top && e.Y < bottom && e.X < right && e.X + e.Length > left)
                || (e.Kind == WorldEditKind.Object
                    && ((e.X >= left && e.X < right && e.Y >= top && e.Y < bottom) || (e.FromX >= left && e.FromX < right && e.FromY >= top && e.FromY < bottom))));
        }

        return edits;
    }

    private static IQueryable<WorldChangeInfo> Infos(IQueryable<WorldChange> changes) =>
        changes.Select(c => new WorldChangeInfo(c.Id, c.UserId, c.User == null ? null : c.User.Username, c.CreatedAt, c.Kind, c.Sequence));

    private static IQueryable<WorldEditInfo> Infos(IQueryable<WorldEdit> edits) =>
        edits.Select(e => new WorldEditInfo(
            new WorldChangeInfo(e.ChangeId, e.Change!.UserId, e.Change.User == null ? null : e.Change.User.Username, e.Change.CreatedAt, e.Change.Kind, e.Change.Sequence),
            e.Kind,
            e.Name,
            e.Number,
            e.X,
            e.Y,
            e.Length,
            e.FromX,
            e.FromY,
            e.Before,
            e.After));
}
