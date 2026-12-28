namespace MythByte.Launcher.Install;

public interface IClientProcess
{
    Task<bool> WaitForExitAsync(int processId, CancellationToken cancellationToken);
    Task<bool> StartAsync(CancellationToken cancellationToken);
}
