namespace MythByte.MapEditor.Documents;

public sealed class EditChange
{
    public object? Before { get; set; }
    public int StampBefore { get; set; }
    public object? After { get; set; }
}
