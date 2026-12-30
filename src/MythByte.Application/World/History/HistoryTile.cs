namespace MythByte.Application.World.History;

public sealed record HistoryTile(string? Source, string Tileset, int TileCount, int Id, string? Name, uint Flip)
{
    public bool IsSameAs(HistoryTile? other) =>
        other is not null
        && Source == other.Source
        && Tileset == other.Tileset
        && Flip == other.Flip
        && (Name is not null && other.Name is not null ? Name == other.Name : Id == other.Id);

    public override string ToString() => Name ?? $"{Tileset} {Id}";
}
