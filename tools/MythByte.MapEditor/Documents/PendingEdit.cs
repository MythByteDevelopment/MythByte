namespace MythByte.MapEditor.Documents;

public sealed class PendingEdit
{
    public object? Value { get; set; }
    public object? ServerValue { get; set; }
    public int StampBelow { get; set; }
    public bool IsUndo { get; set; }
    public int Change { get; set; }
}
