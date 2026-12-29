using MythByte.Launcher.Distribution;
using MythByte.Launcher.Updates;

namespace MythByte.MapEditor.Updates;

public sealed class EditorUpdater(
    IReleaseClient releases,
    EditorPackage package,
    IEditorProcess process,
    UpdatePaths paths,
    SemanticVersion? currentVersion) : IDisposable
{
    private const string LocalBuild = "dev";

    private readonly CancellationTokenSource _closed = new();
    private volatile UpdateState _state = new(UpdatePhase.None);
    private ReleasePackage? _download;

    public UpdateState State => _state;
    public string CurrentVersion => currentVersion?.ToString() ?? string.Empty;
    public Task Running { get; private set; } = Task.CompletedTask;

    public void Start(string? problem = null)
    {
        if (problem is not null)
            _state = new UpdateState(UpdatePhase.Failed, Message: problem);

        if (currentVersion is null || currentVersion.PreRelease == LocalBuild)
            return;

        Running = Task.Run(() => CheckAsync(problem));
    }

    public void Install()
    {
        if (_download is not { } download || _state.IsBusy || _state.NewVersion is not { } version)
            return;

        _state = new UpdateState(UpdatePhase.Downloading, version);
        Running = Task.Run(() => InstallAsync(download, version));
    }

    public void Dispose()
    {
        _closed.Cancel();
        _closed.Dispose();
    }

    private async Task CheckAsync(string? problem)
    {
        try
        {
            if (Directory.Exists(paths.Work))
                Directory.Delete(paths.Work, true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await Console.Error.WriteLineAsync(exception.Message).ConfigureAwait(false);
        }

        try
        {
            var release = await releases.GetLatestAsync(_closed.Token).ConfigureAwait(false);
            if (release.Package is null || release.Version.CompareTo(currentVersion) <= 0)
                return;

            _download = release.Package;
            _state = problem is null
                ? new UpdateState(UpdatePhase.Available, release.Version)
                : new UpdateState(UpdatePhase.Failed, release.Version, Message: problem);
        }
        catch (Exception exception) when (exception is UpdateException or OperationCanceledException)
        {
            await Console.Error.WriteLineAsync(exception.Message).ConfigureAwait(false);
        }
    }

    private async Task InstallAsync(ReleasePackage download, SemanticVersion version)
    {
        try
        {
            var work = Path.Combine(paths.Work, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            var file = Path.Combine(work, download.FileName);
            await releases.DownloadAsync(download, file, new DownloadProgress(this, version, download.Size), _closed.Token).ConfigureAwait(false);

            _state = new UpdateState(UpdatePhase.Installing, version);
            var unpacked = await package.UnpackAsync(file, work, version, _closed.Token).ConfigureAwait(false);
            process.Start(package.ExecutableIn(unpacked), UpdateArguments.ForInstall(paths.Installed, Environment.ProcessId));
            _state = new UpdateState(UpdatePhase.Restarting, version);
        }
        catch (UpdateException exception)
        {
            Fail(version, exception.Message);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Fail(version, "The update could not be unpacked. Check your disk space.");
        }
        catch (OperationCanceledException)
        {
            Fail(version, "The update was cancelled.");
        }
    }

    private void Fail(SemanticVersion version, string message) => _state = new UpdateState(UpdatePhase.Failed, version, Message: message);

    private sealed class DownloadProgress(EditorUpdater updater, SemanticVersion version, long size) : IProgress<long>
    {
        public void Report(long value) =>
            updater._state = new UpdateState(UpdatePhase.Downloading, version, size <= 0 ? 0 : (int)Math.Min(100, value * 100 / size));
    }
}
