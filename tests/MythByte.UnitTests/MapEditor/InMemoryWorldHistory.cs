using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;

namespace MythByte.UnitTests.MapEditor;

public sealed class InMemoryWorldHistory : IWorldHistoryRepository
{
    private readonly Dictionary<string, Guid> _people = [];
    private readonly List<WorldChange> _changes = [];
    private readonly List<WorldEdit> _edits = [];

    public Guid IdOf(string name) => _people.TryGetValue(name, out var id) ? id : _people[name] = Guid.NewGuid();

    public void Add(IEnumerable<WorldChange> changes, IEnumerable<WorldEdit> edits)
    {
        foreach (var change in changes)
        {
            if (change.Id == Guid.Empty)
                change.Id = Guid.NewGuid();
            _changes.Add(change);
        }

        _edits.AddRange(edits);
    }

    public Task<List<WorldChangeInfo>> ListAsync(Guid documentId, WorldHistoryFilter filter, int skip, int take)
    {
        var edits = Edits(documentId).Where(filter.Matches).Select(e => e.Change.Id).ToHashSet();

        return Result(Changes(documentId).Where(c => filter.Matches(c) && (!filter.NeedsEdits || edits.Contains(c.Id))).OrderByDescending(c => c.Sequence).Skip(skip).Take(take));
    }

    public Task<List<WorldEditCount>> CountAsync(IReadOnlyList<Guid> changeIds) =>
        Result(_edits.Where(e => changeIds.Contains(e.ChangeId)).GroupBy(e => (e.ChangeId, e.Kind, Name: e.Kind == WorldEditKind.Tile ? e.Name : string.Empty))
            .Select(g => new WorldEditCount(g.Key.ChangeId, g.Key.Kind, g.Key.Name, g.Key.Kind == WorldEditKind.Tile ? g.Sum(e => e.Length) : g.Select(e => (e.Name, e.Number)).Distinct().Count())));

    public Task<List<WorldPersonInfo>> PeopleAsync(Guid documentId) =>
        Result(Changes(documentId).OrderBy(c => c.Sequence).Select(c => new WorldPersonInfo(c.UserId!.Value, c.UserName!)).Distinct());

    public Task<WorldChangeInfo?> GetCreatedAsync(Guid documentId) => Task.FromResult(Changes(documentId).FirstOrDefault(c => c.Kind == WorldChangeKind.Created));

    public Task<List<WorldEditInfo>> AtAsync(Guid documentId, int x, int y, int? objectId, int take) =>
        Result(Edits(documentId).Where(e => e.Kind == WorldEditKind.Tile ? e.Y == y && e.X <= x && e.X + e.Length > x : e.Kind == WorldEditKind.Object && e.Number == objectId).Reverse().Take(take));

    public Task<List<WorldEditInfo>> FromFirstMatchAsync(Guid documentId, WorldHistoryFilter filter) =>
        Result(Edits(documentId).SkipWhile(e => !filter.Matches(e.Change) || !filter.Matches(e)));

    public Task<List<WorldLastEdit>> NewestFirstAsync(Guid documentId) =>
        Result(Edits(documentId).Where(e => e.Kind is WorldEditKind.Tile or WorldEditKind.Object).Reverse().Select(e => new WorldLastEdit(e.Kind, e.Number, e.X, e.Y, e.Length, e.Change.UserId)));

    public Task<List<WorldEditInfo>> DeletedObjectsAsync(Guid documentId, int take) =>
        Result(Edits(documentId).Where(e => e.Kind == WorldEditKind.Object).GroupBy(e => e.Number).Select(g => g.Last()).Where(e => e.After is null).Take(take));

    private IEnumerable<WorldChangeInfo> Changes(Guid documentId) => _changes.Where(c => c.DocumentId == documentId).Select(InfoOf);

    private IEnumerable<WorldEditInfo> Edits(Guid documentId) =>
        _edits.Where(e => e.DocumentId == documentId).Select(e => new WorldEditInfo(InfoOf(_changes.Single(c => c.Id == e.ChangeId)), e.Kind, e.Name, e.Number, e.X, e.Y, e.Length, e.FromX, e.FromY, e.Before, e.After));

    private WorldChangeInfo InfoOf(WorldChange change) => new(change.Id, change.UserId, _people.First(p => p.Value == change.UserId).Key, change.CreatedAt, change.Kind, change.Sequence);

    private static Task<List<T>> Result<T>(IEnumerable<T> values) => Task.FromResult(values.ToList());
}
