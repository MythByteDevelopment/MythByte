namespace MythByte.MapEditor.Content;

public sealed record Stamp(string Name, int Width, int Height, IReadOnlyList<StampCell> Cells);

public sealed record StampCell(int X, int Y, TileRef Tile);
