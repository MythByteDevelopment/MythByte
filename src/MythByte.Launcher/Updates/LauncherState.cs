using MythByte.Launcher.Distribution;

namespace MythByte.Launcher.Updates;

public sealed record LauncherState(
    LauncherPhase Phase,
    string Message,
    SemanticVersion? InstalledVersion = null,
    SemanticVersion? NewVersion = null,
    long DownloadedBytes = 0,
    long TotalBytes = 0)
{
    public bool CanCancel => Phase is LauncherPhase.Checking or LauncherPhase.Downloading;
    public float Progress => TotalBytes <= 0 ? 0f : Math.Clamp((float)DownloadedBytes / TotalBytes, 0f, 1f);
}
