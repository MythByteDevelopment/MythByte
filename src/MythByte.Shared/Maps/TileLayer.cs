namespace MythByte.Shared.Maps;

public sealed class TileLayer(string name, int width, int height, int[] gids, uint[]? flips = null)
{
    public string Name { get; } = name;
    public int Width { get; } = width;
    public int Height { get; } = height;

    internal int[] Gids => gids;

    public int GidAt(int x, int y) => IsInside(x, y) ? gids[y * Width + x] : 0;

    public uint FlipAt(int x, int y) => flips is not null && IsInside(x, y) ? flips[y * Width + x] : 0;

    internal TileLayer WithGids(int[] newGids) => new(Name, Width, Height, newGids, flips);

    private bool IsInside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
}
