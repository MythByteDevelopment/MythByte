using MythByte.Shared.World.Live;

namespace MythByte.MapEditor.Live;

public abstract record LiveEvent(Guid DocumentId)
{
    public sealed record Edited(Guid DocumentId, int Sequence, LiveBatch Batch) : LiveEvent(DocumentId);

    public sealed record Accepted(Guid DocumentId, int Number, int Sequence) : LiveEvent(DocumentId);

    public sealed record Saved(Guid DocumentId, int Sequence) : LiveEvent(DocumentId);

    public sealed record PeopleChanged(Guid DocumentId, IReadOnlyList<LivePerson> People) : LiveEvent(DocumentId);

    public sealed record CursorMoved(Guid DocumentId, Guid EditorId, LiveCursor Cursor) : LiveEvent(DocumentId);

    public sealed record Renamed(Guid DocumentId, string Name, string By) : LiveEvent(DocumentId);

    public sealed record Deleted(Guid DocumentId, string By) : LiveEvent(DocumentId);

    public sealed record Restored(Guid DocumentId, string By) : LiveEvent(DocumentId);

    public sealed record Disconnected() : LiveEvent(Guid.Empty);
}
