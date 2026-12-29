using System.ComponentModel;
using System.Diagnostics;
using MythByte.Launcher.Updates;

namespace MythByte.MapEditor.Updates;

public class EditorProcess : IEditorProcess
{
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(30);

    public void Start(string executable, IReadOnlyList<string> arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(executable, arguments)
            {
                WorkingDirectory = Path.GetDirectoryName(executable)!,
                UseShellExecute = false
            });
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or InvalidOperationException)
        {
            throw new UpdateException("The new version could not be started.", exception);
        }
    }

    public async Task<bool> WaitForExitAsync(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            using var timeout = new CancellationTokenSource(ExitTimeout);
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            return true;
        }
        catch (ArgumentException)
        {
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
