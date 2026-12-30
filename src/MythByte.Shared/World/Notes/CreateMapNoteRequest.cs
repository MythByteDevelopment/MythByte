namespace MythByte.Shared.World.Notes;

public class CreateMapNoteRequest
{
    public Guid MapId { get; init; }
    public MapNoteArea Area { get; init; } = new();
    public string Text { get; init; } = string.Empty;
}
