namespace MythByte.Shared.World.Notes;

public sealed record MapNoteReplyResponse
{
    public required Guid Id { get; init; }
    public required string Text { get; init; }
    public required string Author { get; init; }
    public required DateTime CreatedAt { get; init; }
}
