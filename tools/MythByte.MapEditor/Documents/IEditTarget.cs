namespace MythByte.MapEditor.Documents;

public interface IEditTarget
{
    object? Get(EditKey key);
    void Set(EditKey key, object? value);
}
