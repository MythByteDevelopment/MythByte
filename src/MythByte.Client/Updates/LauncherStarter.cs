using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace MythByte.Client.Updates;

public class LauncherStarter(string clientDirectory) : ILauncherStarter
{
    private readonly string _pathFile = Path.GetFullPath(Path.Combine(clientDirectory, "..", LauncherContract.PathFileName));

    public string? LauncherPath
    {
        get
        {
            try
            {
                if (!File.Exists(_pathFile))
                    return null;

                var path = File.ReadAllText(_pathFile).Trim();
                return File.Exists(path) ? path : null;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }

    public bool IsAvailable => LauncherPath is not null;

    public bool TryStart()
    {
        if (LauncherPath is not { } path)
            return false;

        try
        {
            using var process = Process.Start(new ProcessStartInfo(path)
            {
                ArgumentList = { LauncherContract.FromClientArgument, Environment.ProcessId.ToString(CultureInfo.InvariantCulture) },
                WorkingDirectory = Path.GetDirectoryName(path),
                UseShellExecute = false
            });

            return process is not null;
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or InvalidOperationException)
        {
            return false;
        }
    }
}
