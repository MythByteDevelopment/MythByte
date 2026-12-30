using MythByte.Shared.World.Live;

namespace MythByte.Application.World.Live;

internal sealed class LiveDocument(Guid id, string name, int version, ILiveContent content, DateTimeOffset now)
{
    private readonly Dictionary<string, (LiveUser User, LivePerson Person)> _people = [];
    private readonly Dictionary<Guid, int> _lastBatches = [];
    private readonly LiveHistory _history = new(id);
    private int _savedSequence = version;
    private Guid? _lastUserId;

    public Guid Id { get; } = id;
    public Guid SessionId { get; } = Guid.NewGuid();
    public string Name { get; set; } = name;
    public SemaphoreSlim Editing { get; } = new(1, 1);
    public SemaphoreSlim Saving { get; } = new(1, 1);
    public int Sequence { get; private set; } = version;
    public bool IsClosed { get; set; }
    public bool HasChanges => Sequence > _savedSequence;
    public bool IsEmpty => _people.Count == 0;
    public DateTimeOffset LastUsed { get; private set; } = now;
    public IReadOnlyList<string> Connections => _people.Keys.ToList();
    public IReadOnlyList<LivePerson> People => _people.Values.Select(p => p.Person).ToList();

    public LiveJoined Join(LiveUser user, Guid editorId)
    {
        foreach (var (connection, _) in _people.Where(p => p.Value.Person.EditorId == editorId).ToList())
            _people.Remove(connection);

        var colors = _people.Values.Select(p => p.Person.Color).ToHashSet();
        var color = Enumerable.Range(0, _people.Count + 1).First(c => !colors.Contains(c));
        _people[user.ConnectionId] = (user, new LivePerson(editorId, user.Name, color, LiveCursor.None));

        return new LiveJoined(Id, Name, content.Write(), SessionId, Sequence, _savedSequence, _lastBatches.GetValueOrDefault(editorId), People);
    }

    public bool Leave(string connectionId, DateTimeOffset now)
    {
        LastUsed = now;

        return _people.Remove(connectionId);
    }

    public LivePerson? PersonOf(string connectionId) => _people.TryGetValue(connectionId, out var person) ? person.Person : null;

    public void MoveCursor(string connectionId, LiveCursor cursor)
    {
        var (user, person) = _people[connectionId];
        _people[connectionId] = (user, person with { Cursor = cursor });
    }

    public LiveBatch? Apply(string connectionId, LiveBatch batch, DateTimeOffset now)
    {
        var (user, person) = _people[connectionId];
        if (batch.Number <= _lastBatches.GetValueOrDefault(person.EditorId))
            return null;

        var applied = content.Apply(batch, Sequence + 1, person.EditorId);
        Sequence++;
        _history.Add(applied.History, Sequence, person.EditorId, user.UserId, now.UtcDateTime);
        _lastBatches[person.EditorId] = batch.Number;
        _lastUserId = user.UserId;
        LastUsed = now;

        return applied.Batch;
    }

    public LiveSnapshot Snapshot() => new(content.Write(), Sequence, _lastUserId, _history.Snapshot());

    public void MarkSaved(LiveSnapshot snapshot)
    {
        _savedSequence = snapshot.Sequence;
        _history.MarkSaved(snapshot.History.Count);
    }
}
