using Microsoft.Extensions.Options;
using MythByte.Client.Updates;
using MythByte.Launcher.Options;

namespace MythByte.Launcher.Install;

public class InstallPaths(IOptions<LauncherOptions> options)
{
    public string Root { get; } = string.IsNullOrWhiteSpace(options.Value.InstallDirectory)
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "MythByte")
        : Path.GetFullPath(options.Value.InstallDirectory);

    public string Client => Path.Combine(Root, "client");
    public string Staging => Path.Combine(Root, "client.new");
    public string Backup => Path.Combine(Root, "client.old");
    public string Downloads => Path.Combine(Root, "downloads");
    public string Lock => Path.Combine(Root, "launcher.lock");
    public string LauncherPath => Path.Combine(Root, LauncherContract.PathFileName);
}
