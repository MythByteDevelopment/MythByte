namespace MythByte.MapEditor.Documents;

public sealed record PlacedTile(string TilesetKey, int TileId, string? Name, uint Flip)
{
    public override int GetHashCode() => (TileId * 397) ^ TilesetKey.Length ^ (int)(Flip >> 28);
}
