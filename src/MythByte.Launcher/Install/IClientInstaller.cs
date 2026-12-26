using MythByte.Launcher.Distribution;

namespace MythByte.Launcher.Install;

public interface IClientInstaller
{
    SemanticVersion? InstalledVersion { get; }
    void Prepare();
    string DownloadPath(string fileName);
    Task InstallAsync(string packagePath, SemanticVersion version, CancellationToken cancellationToken);
    void Commit();
    Task<bool> RollbackAsync();
}
