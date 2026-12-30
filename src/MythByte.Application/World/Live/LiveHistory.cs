using MythByte.Application.World.History;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.Application.World.Live;

internal sealed class LiveHistory(Guid documentId)
{
    private readonly Dictionary<(Guid Editor, int Change), Guid> _changes = [];
    private readonly List<Entry> _unsaved = [];

    public void Add(IReadOnlyList<HistoryEdit> edits, int sequence, Guid editorId, Guid userId, DateTime at)
    {
        var unnumbered = Guid.NewGuid();
        foreach (var group in edits.GroupBy(e => e.Change))
        {
            var isNew = true;
            var id = unnumbered;
            if (group.Key != 0)
            {
                isNew = !_changes.TryGetValue((editorId, group.Key), out id);
                if (isNew)
                    _changes[(editorId, group.Key)] = id = Guid.NewGuid();
            }

            var kind = group.All(e => e.IsUndo) ? WorldChangeKind.TurnedBack : WorldChangeKind.Edited;
            _unsaved.Add(new Entry(id, isNew, kind, userId, at, sequence, group.ToList()));
        }
    }

    public LiveHistorySnapshot Snapshot()
    {
        var entries = _unsaved.ToList();
        var changes = entries.Where(e => e.IsNew).Select(e => new WorldChange
        {
            Id = e.ChangeId,
            DocumentId = documentId,
            UserId = e.UserId,
            Kind = e.Kind,
            Sequence = e.Sequence,
            CreatedAt = e.At
        });
        var edits = entries.SelectMany(e => e.Edits.Select(h => h.ToEntity(documentId, e.ChangeId, e.Sequence)));

        return new LiveHistorySnapshot(entries.Count, changes, edits);
    }

    public void MarkSaved(int count) => _unsaved.RemoveRange(0, count);

    private sealed record Entry(Guid ChangeId, bool IsNew, WorldChangeKind Kind, Guid UserId, DateTime At, int Sequence, IReadOnlyList<HistoryEdit> Edits);
}
