using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Options;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Options;

namespace MythByte.Launcher.Install;

public class ClientProcess(InstallPaths paths, ClientPlatform platform, IOptions<LauncherOptions> options) : IClientProcess
{
    public async Task<bool> WaitForExitAsync(int processId, CancellationToken cancellationToken)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return await ExitsWithinAsync(process, options.Value.ClientExitTimeoutSeconds, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return true;
        }
    }

    public async Task<bool> StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(Path.Combine(paths.Client, platform.ExecutableName))
            {
                WorkingDirectory = paths.Client,
                UseShellExecute = false
            });

            if (process is null)
                return false;

            return !await ExitsWithinAsync(process, options.Value.StartCheckSeconds, cancellationToken).ConfigureAwait(false) || process.ExitCode == 0;
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or InvalidOperationException)
        {
            return false;
        }
    }

    private static async Task<bool> ExitsWithinAsync(Process process, int seconds, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));

        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
