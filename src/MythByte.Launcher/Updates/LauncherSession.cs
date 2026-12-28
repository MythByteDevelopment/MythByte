using MythByte.Launcher.Distribution;
using MythByte.Launcher.Install;

namespace MythByte.Launcher.Updates;

public sealed class LauncherSession(IReleaseClient releases, IClientInstaller installer, IClientProcess client, LaunchArguments arguments) : ILauncherSession, IDisposable
{
    private readonly CancellationTokenSource _closed = new();
    private CancellationTokenSource? _cancel;
    private volatile LauncherState _state = new(LauncherPhase.Checking, "Checking for updates...");

    public LauncherState State => _state;
    public Task Running { get; private set; } = Task.CompletedTask;

    public void Start() => Run(UpdateAndPlayAsync);

    public void Play() => Run(_ => StartInstalledAsync());

    public void Cancel()
    {
        if (_state.CanCancel)
            _cancel?.Cancel();
    }

    public void Dispose()
    {
        _closed.Cancel();
        _cancel?.Dispose();
        _closed.Dispose();
    }

    private void Run(Func<CancellationToken, Task> action)
    {
        if (!Running.IsCompleted)
            return;

        _cancel?.Dispose();
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(_closed.Token);
        var token = _cancel.Token;
        _state = new LauncherState(LauncherPhase.Checking, "Checking for updates...");
        Running = Task.Run(() => GuardAsync(action, token));
    }

    private async Task GuardAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        try
        {
            try
            {
                await action(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!_closed.IsCancellationRequested && installer.InstalledVersion is not null)
            {
                await StartInstalledAsync().ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            Stop("The download was cancelled.");
        }
        catch (UpdateException exception)
        {
            Stop(exception.Message);
        }
        catch (Exception)
        {
            Stop("Something went wrong. Try again.");
        }
    }

    private async Task UpdateAndPlayAsync(CancellationToken cancellationToken)
    {
        if (arguments.ClientProcessId is { } processId && !await client.WaitForExitAsync(processId, cancellationToken).ConfigureAwait(false))
            throw new UpdateException("MythByte is still running. Close it and try again.");

        installer.Prepare();
        var installed = installer.InstalledVersion;
        _state = _state with { InstalledVersion = installed };

        var (release, problem) = await FindUpdateAsync(installed, cancellationToken).ConfigureAwait(false);
        if (release?.Package is not { } package)
        {
            if (installed is null || arguments.ClientProcessId is not null)
                throw new UpdateException(problem);

            await StartInstalledAsync().ConfigureAwait(false);
            return;
        }

        var path = installer.DownloadPath(package.FileName);
        _state = _state with { Phase = LauncherPhase.Downloading, Message = "Downloading...", NewVersion = release.Version, TotalBytes = package.Size };
        await releases.DownloadAsync(package, path, new DownloadProgress(this), cancellationToken).ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();
        _state = _state with { Phase = LauncherPhase.Installing, Message = "Installing..." };
        await installer.InstallAsync(path, release.Version, _closed.Token).ConfigureAwait(false);

        await StartUpdatedAsync(release.Version).ConfigureAwait(false);
    }

    private async Task<(ClientRelease? Release, string Problem)> FindUpdateAsync(SemanticVersion? installed, CancellationToken cancellationToken)
    {
        try
        {
            var latest = await releases.GetLatestAsync(cancellationToken).ConfigureAwait(false);
            if (installed is not null && latest.Version.CompareTo(installed) <= 0)
                return (null, "You already have the newest version. The server is probably being updated. Try again in a few minutes.");

            return latest.Package is null
                ? (null, $"v{latest.Version} cannot be downloaded yet. Try again in a few minutes.")
                : (latest, string.Empty);
        }
        catch (UpdateException exception)
        {
            return (null, exception.Message);
        }
    }

    private async Task StartInstalledAsync()
    {
        var installed = installer.InstalledVersion ?? throw new UpdateException("MythByte is not installed yet.");
        _state = new LauncherState(LauncherPhase.Starting, "Starting MythByte...", installed);

        if (!await client.StartAsync(_closed.Token).ConfigureAwait(false))
            throw new UpdateException($"v{installed} did not start.");

        _state = _state with { Phase = LauncherPhase.Finished };
    }

    private async Task StartUpdatedAsync(SemanticVersion version)
    {
        _state = new LauncherState(LauncherPhase.Starting, "Starting MythByte...", version);

        if (await client.StartAsync(_closed.Token).ConfigureAwait(false))
        {
            installer.Commit();
            _state = _state with { Phase = LauncherPhase.Finished };
            return;
        }

        var restored = await installer.RollbackAsync().ConfigureAwait(false);
        throw new UpdateException(restored
            ? $"v{version} did not start, so v{installer.InstalledVersion} was put back."
            : $"v{version} did not start.");
    }

    private void Stop(string message) => _state = new LauncherState(LauncherPhase.Stopped, message, installer.InstalledVersion);

    private sealed class DownloadProgress(LauncherSession session) : IProgress<long>
    {
        public void Report(long value) => session._state = session._state with { DownloadedBytes = value };
    }
}
