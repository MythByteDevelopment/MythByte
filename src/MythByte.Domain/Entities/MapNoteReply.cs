namespace MythByte.Domain.Entities;

public class MapNoteReply : Entity
{
    public Guid NoteId { get; set; }
    public MapNote? Note { get; set; }
    public required string Text { get; set; }
    public Guid AuthorId { get; set; }
    public User? Author { get; set; }
}
