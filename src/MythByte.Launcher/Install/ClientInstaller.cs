using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Updates;

namespace MythByte.Launcher.Install;

public sealed class ClientInstaller(InstallPaths paths, ClientPlatform platform) : IClientInstaller, IDisposable
{
    private const string PackageFolder = "MythByte";
    private const string VersionFile = "MythByte.Client.dll";
    private const int MoveAttempts = 10;

    private static readonly TimeSpan MoveRetryDelay = TimeSpan.FromMilliseconds(300);

    private FileStream? _lock;

    public SemanticVersion? InstalledVersion => VersionOf(paths.Client);

    public void Prepare()
    {
        try
        {
            Directory.CreateDirectory(paths.Root);
            _lock ??= Lock();

            if (Directory.Exists(paths.Backup) && InstalledVersion is null)
            {
                Delete(paths.Client);
                Directory.Move(paths.Backup, paths.Client);
            }

            Delete(paths.Backup);
            Delete(paths.Staging);
            Delete(paths.Downloads);

            if (Environment.ProcessPath is { } launcher)
                File.WriteAllText(paths.LauncherPath, launcher);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new UpdateException("The game folder cannot be changed. Close MythByte and try again.", exception);
        }
    }

    public string DownloadPath(string fileName)
    {
        try
        {
            Directory.CreateDirectory(paths.Downloads);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new UpdateException("The download folder cannot be created.", exception);
        }

        return Path.Combine(paths.Downloads, fileName);
    }

    public async Task InstallAsync(string packagePath, SemanticVersion version, CancellationToken cancellationToken)
    {
        try
        {
            Delete(paths.Staging);
            Directory.CreateDirectory(paths.Staging);
            await ExtractAsync(packagePath, cancellationToken).ConfigureAwait(false);

            var staged = Path.Combine(paths.Staging, PackageFolder);
            if (VersionOf(staged) != version)
                throw new UpdateException("The update does not contain the expected version and was not installed.");

            cancellationToken.ThrowIfCancellationRequested();
            Delete(paths.Backup);
            await SwapAsync(staged).ConfigureAwait(false);
            Delete(paths.Staging);
            Delete(paths.Downloads);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new UpdateException("The update could not be installed. Close MythByte and try again.", exception);
        }
    }

    public void Commit()
    {
        try
        {
            Delete(paths.Backup);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
        }
    }

    public async Task<bool> RollbackAsync()
    {
        if (VersionOf(paths.Backup) is null)
            return false;

        try
        {
            Delete(paths.Staging);
            await MoveAsync(paths.Client, paths.Staging).ConfigureAwait(false);
            await MoveAsync(paths.Backup, paths.Client).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new UpdateException("The previous version could not be put back. Restart the launcher.", exception);
        }
    }

    public void Dispose() => _lock?.Dispose();

    private FileStream Lock()
    {
        try
        {
            return new FileStream(paths.Lock, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException exception)
        {
            throw new UpdateException("The launcher is already running.", exception);
        }
    }

    private async Task ExtractAsync(string packagePath, CancellationToken cancellationToken)
    {
        if (platform.ArchiveExtension == ".zip")
        {
            await ZipFile.ExtractToDirectoryAsync(packagePath, paths.Staging, cancellationToken).ConfigureAwait(false);
            return;
        }

        await using var file = File.OpenRead(packagePath);
        await using var gzip = new GZipStream(file, CompressionMode.Decompress);
        await TarFile.ExtractToDirectoryAsync(gzip, paths.Staging, overwriteFiles: false, cancellationToken).ConfigureAwait(false);
    }

    private async Task SwapAsync(string staged)
    {
        if (Directory.Exists(paths.Client))
            await MoveAsync(paths.Client, paths.Backup).ConfigureAwait(false);

        try
        {
            await MoveAsync(staged, paths.Client).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (Directory.Exists(paths.Backup))
                await MoveAsync(paths.Backup, paths.Client).ConfigureAwait(false);
            throw;
        }
    }

    private SemanticVersion? VersionOf(string directory)
    {
        var versionFile = Path.Combine(directory, VersionFile);
        if (!File.Exists(versionFile) || !File.Exists(Path.Combine(directory, platform.ExecutableName)))
            return null;

        return SemanticVersion.Parse(FileVersionInfo.GetVersionInfo(versionFile).ProductVersion);
    }

    private static async Task MoveAsync(string source, string destination)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Move(source, destination);
                return;
            }
            catch (Exception exception) when (attempt < MoveAttempts && exception is (IOException or UnauthorizedAccessException))
            {
                await Task.Delay(MoveRetryDelay).ConfigureAwait(false);
            }
        }
    }

    private static void Delete(string directory)
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }
}
