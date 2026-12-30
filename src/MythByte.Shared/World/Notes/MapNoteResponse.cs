namespace MythByte.Shared.World.Notes;

public sealed record MapNoteResponse
{
    public required Guid Id { get; init; }
    public required Guid MapId { get; init; }
    public required string MapName { get; init; }
    public required int X { get; init; }
    public required int Y { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required string Text { get; init; }
    public required Guid AuthorId { get; init; }
    public required string Author { get; init; }
    public required DateTime CreatedAt { get; init; }
    public Guid? AssigneeId { get; init; }
    public string? Assignee { get; init; }
    public DateTime? ResolvedAt { get; init; }
    public string? ResolvedBy { get; init; }
    public required int Version { get; init; }
    public IReadOnlyList<MapNoteReplyResponse> Replies { get; init; } = [];
}
