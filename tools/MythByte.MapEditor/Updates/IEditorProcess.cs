namespace MythByte.MapEditor.Updates;

public interface IEditorProcess
{
    void Start(string executable, IReadOnlyList<string> arguments);
    Task<bool> WaitForExitAsync(int processId);
}
