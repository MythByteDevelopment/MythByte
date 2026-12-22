namespace MythByte.Shared.Maps;

public sealed record MapObject(
    int Id,
    string Type,
    string Name,
    double X,
    double Y,
    double Width,
    double Height,
    IReadOnlyDictionary<string, string> Properties,
    int Gid = 0)
{
    public string? Sprite => Properties.TryGetValue(MapObjectTypes.SpriteProperty, out var sprite) && sprite.Length > 0 ? sprite : null;
}
