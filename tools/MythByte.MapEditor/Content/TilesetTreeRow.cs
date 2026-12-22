using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Content;

public sealed record TilesetTreeRow(string Path, string Label, int Depth, Tileset? Tileset)
{
    public bool IsFolder => Tileset is null;
}
