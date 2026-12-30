namespace MythByte.Domain.Entities;

public class MapNote : Entity
{
    public Guid MapId { get; set; }
    public WorldDocument? Map { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; } = 1;
    public int Height { get; set; } = 1;
    public required string Text { get; set; }
    public Guid AuthorId { get; set; }
    public User? Author { get; set; }
    public Guid? AssigneeId { get; set; }
    public User? Assignee { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public Guid? ResolverId { get; set; }
    public User? Resolver { get; set; }
    public int Version { get; set; } = 1;
    public List<MapNoteReply> Replies { get; set; } = [];
}
