namespace MythByte.MapEditor.Content;

public sealed record StampFile(string Name, int Width, int Height, List<StampFileCell> Cells);

public sealed record StampFileCell(int X, int Y, string Tileset, int Id, string? Name);
