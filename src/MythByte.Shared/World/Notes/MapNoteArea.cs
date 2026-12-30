namespace MythByte.Shared.World.Notes;

public sealed record MapNoteArea
{
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; } = 1;
    public int Height { get; init; } = 1;
}
