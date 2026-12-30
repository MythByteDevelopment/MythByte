using MythByte.Shared.World.Live;
using MythByte.Shared.World.Notes;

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

    public sealed record NoteChanged(Guid DocumentId, MapNoteResponse Note) : LiveEvent(DocumentId);

    public sealed record NoteDeleted(Guid DocumentId, Guid NoteId) : LiveEvent(DocumentId);

    public sealed record Disconnected() : LiveEvent(Guid.Empty);
}
