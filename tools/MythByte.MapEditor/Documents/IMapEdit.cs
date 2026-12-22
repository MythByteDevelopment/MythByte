namespace MythByte.MapEditor.Documents;

public interface IMapEdit
{
    void Apply(MapDocument document);
    void Revert(MapDocument document);
}
