namespace MythByte.MapEditor.Documents;

public sealed class EditStep(int id)
{
    public int Id { get; } = id;
    public Dictionary<EditKey, EditChange> Changes { get; } = [];
}
