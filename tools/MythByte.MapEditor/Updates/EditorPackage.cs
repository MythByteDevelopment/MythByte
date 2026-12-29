using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Updates;

namespace MythByte.MapEditor.Updates;

public class EditorPackage(ClientPlatform platform)
{
    public const string Folder = "MythByteMapEditor";
    private const string VersionFile = "MythByte.MapEditor.dll";
    private const string BackupSuffix = ".old";
    private const int Attempts = 20;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(500);

    public static ClientPlatform CurrentPlatform() => OperatingSystem.IsWindows()
        ? new ClientPlatform("win-x64", ".zip", "MythByte.MapEditor.exe", "MythByte-MapEditor")
        : new ClientPlatform("linux-x64", ".tar.gz", "MythByte.MapEditor", "MythByte-MapEditor");

    public string ExecutableIn(string folder) => Path.Combine(folder, platform.ExecutableName);

    public async Task<string> UnpackAsync(string package, string directory, SemanticVersion version, CancellationToken cancellationToken)
    {
        if (platform.ArchiveExtension == ".zip")
        {
            await ZipFile.ExtractToDirectoryAsync(package, directory, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await using var file = File.OpenRead(package);
            await using var gzip = new GZipStream(file, CompressionMode.Decompress);
            await TarFile.ExtractToDirectoryAsync(gzip, directory, false, cancellationToken).ConfigureAwait(false);
        }

        var unpacked = Path.Combine(directory, Folder);
        if (VersionOf(unpacked) != version)
            throw new UpdateException("The update does not contain the expected version and was not installed.");

        return unpacked;
    }

    public async Task ReplaceAsync(string source, string target)
    {
        target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(target));
        if (!File.Exists(ExecutableIn(target)))
            throw new UpdateException("The map editor folder was not found.");

        var backup = target + BackupSuffix;
        try
        {
            await RetryAsync(() =>
            {
                if (Directory.Exists(backup))
                    Directory.Delete(backup, true);
                Directory.Move(target, backup);
            }).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new UpdateException("The map editor folder is in use. Close other map editor windows and try again.", exception);
        }

        try
        {
            Copy(source, target);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (Directory.Exists(target))
                Directory.Delete(target, true);
            Directory.Move(backup, target);
            throw new UpdateException("The update could not be copied. Check your disk space.", exception);
        }
    }

    private SemanticVersion? VersionOf(string folder)
    {
        var file = Path.Combine(folder, VersionFile);

        return File.Exists(file) && File.Exists(ExecutableIn(folder))
            ? SemanticVersion.Parse(FileVersionInfo.GetVersionInfo(file).ProductVersion)
            : null;
    }

    private static void Copy(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
    }

    private static async Task RetryAsync(Action action)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                action();
                return;
            }
            catch (Exception exception) when (attempt < Attempts && exception is (IOException or UnauthorizedAccessException))
            {
                await Task.Delay(RetryDelay).ConfigureAwait(false);
            }
        }
    }
}
