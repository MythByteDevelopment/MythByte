namespace MythByte.MapEditor.Documents;

public sealed class PropertiesEdit(IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after) : IMapEdit
{
    public void Apply(MapDocument document) => document.SetProperties(after);

    public void Revert(MapDocument document) => document.SetProperties(before);
}
