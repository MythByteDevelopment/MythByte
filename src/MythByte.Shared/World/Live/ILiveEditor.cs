using MythByte.Shared.World.Notes;

namespace MythByte.Shared.World.Live;

public interface ILiveEditor
{
    Task Edited(Guid documentId, int sequence, LiveBatch batch);
    Task Accepted(Guid documentId, int number, int sequence);
    Task Saved(Guid documentId, int sequence);
    Task PeopleChanged(Guid documentId, IReadOnlyList<LivePerson> people);
    Task CursorMoved(Guid documentId, Guid editorId, LiveCursor cursor);
    Task Renamed(Guid documentId, string name, string by);
    Task Deleted(Guid documentId, string by);
    Task NoteChanged(Guid documentId, MapNoteResponse note);
    Task NoteDeleted(Guid documentId, Guid noteId);
}
