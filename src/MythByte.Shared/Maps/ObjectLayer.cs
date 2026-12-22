namespace MythByte.Shared.Maps;

public sealed class ObjectLayer(string name, IReadOnlyList<MapObject> objects)
{
    public string Name { get; } = name;
    public IReadOnlyList<MapObject> Objects { get; } = objects;
}
