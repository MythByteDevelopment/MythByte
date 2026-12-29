namespace MythByte.Shared.World;

public class WorldDocumentSummary
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required int Version { get; init; }
    public required DateTime UpdatedAt { get; init; }
    public string? UpdatedBy { get; init; }
}
