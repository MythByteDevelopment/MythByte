namespace MythByte.Shared.World;

public class SaveWorldDocumentRequest
{
    public int Version { get; init; }
    public string Content { get; init; } = string.Empty;
}
