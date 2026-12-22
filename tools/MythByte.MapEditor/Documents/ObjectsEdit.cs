using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Documents;

public sealed class ObjectsEdit(IReadOnlyList<ObjectLayer> before, IReadOnlyList<ObjectLayer> after) : IMapEdit
{
    public void Apply(MapDocument document) => document.SetObjectLayers(after);

    public void Revert(MapDocument document) => document.SetObjectLayers(before);
}
