using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Documents;

public sealed record PlacedObject(string Layer, MapObject Object, PlacedTile? Tile)
{
    public bool Equals(PlacedObject? other) =>
        other is not null
        && Layer == other.Layer
        && Tile == other.Tile
        && Object with { Properties = other.Object.Properties, Gid = other.Object.Gid } == other.Object
        && Object.Properties.Count == other.Object.Properties.Count
        && Object.Properties.All(p => other.Object.Properties.TryGetValue(p.Key, out var value) && value == p.Value);

    public override int GetHashCode() => Object.Id;
}
