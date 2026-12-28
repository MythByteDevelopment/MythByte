using Moq;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Install;
using MythByte.Launcher.Updates;

namespace MythByte.UnitTests.Launcher;

public class LauncherSessionTests
{
    private const string DownloadPath = "downloads/package";
    private static readonly SemanticVersion Old = new(1, 0, 0);
    private static readonly SemanticVersion New = new(1, 1, 0);
    private static readonly ReleasePackage Package = new("package", 100, new Uri("https://files.test/package"), new Uri("https://files.test/checksum"));

    private readonly Mock<IReleaseClient> _releases = new();
    private readonly Mock<IClientInstaller> _installer = new();
    private readonly Mock<IClientProcess> _client = new();
    private SemanticVersion? _installed = Old;

    public LauncherSessionTests()
    {
        _installer.Setup(i => i.InstalledVersion).Returns(() => _installed);
        _installer.Setup(i => i.DownloadPath("package")).Returns(DownloadPath);
        _installer.Setup(i => i.InstallAsync(DownloadPath, New, It.IsAny<CancellationToken>())).Callback(() => _installed = New).Returns(Task.CompletedTask);
        _releases.Setup(r => r.GetLatestAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ClientRelease(New, Package));
        _client.Setup(c => c.StartAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _client.Setup(c => c.WaitForExitAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    private LauncherSession Create(int? clientProcessId = null) => new(_releases.Object, _installer.Object, _client.Object, new LaunchArguments(clientProcessId));

    private async Task<LauncherState> RunAsync(int? clientProcessId = null)
    {
        using var sut = Create(clientProcessId);
        sut.Start();
        await sut.Running;
        return sut.State;
    }

    private void VerifyInstalled(Times times) =>
        _installer.Verify(i => i.InstallAsync(It.IsAny<string>(), It.IsAny<SemanticVersion>(), It.IsAny<CancellationToken>()), times);

    [Fact]
    public async Task Start_NewVersion_InstallsStartsAndCommits()
    {
        var state = await RunAsync();

        Assert.Equal(LauncherPhase.Finished, state.Phase);
        VerifyInstalled(Times.Once());
        _client.Verify(c => c.StartAsync(It.IsAny<CancellationToken>()), Times.Once);
        _installer.Verify(i => i.Commit(), Times.Once);
    }

    [Fact]
    public async Task Start_NothingInstalled_InstallsAndStarts()
    {
        _installed = null;

        var state = await RunAsync();

        Assert.Equal(LauncherPhase.Finished, state.Phase);
        VerifyInstalled(Times.Once());
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(2, 0, 0)]
    public async Task Start_SameOrNewerInstalled_StartsWithoutDownload(int major, int minor, int patch)
    {
        _installed = new SemanticVersion(major, minor, patch);

        var state = await RunAsync();

        Assert.Equal(LauncherPhase.Finished, state.Phase);
        VerifyInstalled(Times.Never());
        _client.Verify(c => c.StartAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Start_CheckFailsWithClientInstalled_StartsInstalledClient()
    {
        _releases.Setup(r => r.GetLatestAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new UpdateException("No internet."));

        var state = await RunAsync();

        Assert.Equal(LauncherPhase.Finished, state.Phase);
        _client.Verify(c => c.StartAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Start_CheckFailsWithNothingInstalled_ShowsProblem()
    {
        _installed = null;
        _releases.Setup(r => r.GetLatestAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new UpdateException("No internet."));

        var state = await RunAsync();

        Assert.Equal((LauncherPhase.Stopped, "No internet."), (state.Phase, state.Message));
    }

    [Fact]
    public async Task Start_PackageNotUploadedYet_StartsInstalledClient()
    {
        _releases.Setup(r => r.GetLatestAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ClientRelease(New, null));

        var state = await RunAsync();

        Assert.Equal(LauncherPhase.Finished, state.Phase);
        VerifyInstalled(Times.Never());
    }

    [Fact]
    public async Task Start_FromRejectedClientWithoutNewVersion_ExplainsInsteadOfStarting()
    {
        _installed = New;

        var state = await RunAsync(clientProcessId: 42);

        Assert.Equal(LauncherPhase.Stopped, state.Phase);
        Assert.Contains("already have the newest version", state.Message);
        _client.Verify(c => c.WaitForExitAsync(42, It.IsAny<CancellationToken>()), Times.Once);
        _client.Verify(c => c.StartAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Start_OldClientKeepsRunning_ChangesNothing()
    {
        _client.Setup(c => c.WaitForExitAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var state = await RunAsync(clientProcessId: 42);

        Assert.Equal(LauncherPhase.Stopped, state.Phase);
        _installer.Verify(i => i.Prepare(), Times.Never);
    }

    [Fact]
    public async Task Start_DownloadFails_StopsAndKeepsOldVersion()
    {
        _releases
            .Setup(r => r.DownloadAsync(Package, DownloadPath, It.IsAny<IProgress<long>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UpdateException("Damaged."));

        var state = await RunAsync();

        Assert.Equal(new LauncherState(LauncherPhase.Stopped, "Damaged.", Old), state);
        VerifyInstalled(Times.Never());
    }

    [Fact]
    public async Task Start_NewVersionDoesNotStart_RollsBack()
    {
        _client.Setup(c => c.StartAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _installer.Setup(i => i.RollbackAsync()).Callback(() => _installed = Old).ReturnsAsync(true);

        var state = await RunAsync();

        Assert.Equal(new LauncherState(LauncherPhase.Stopped, "v1.1.0 did not start, so v1.0.0 was put back.", Old), state);
        _installer.Verify(i => i.Commit(), Times.Never);
    }

    [Fact]
    public async Task Cancel_WhileDownloading_StartsOldVersion()
    {
        var downloading = BlockDownload();
        using var sut = Create();
        sut.Start();
        await downloading;

        sut.Cancel();
        await sut.Running;

        Assert.Equal(LauncherPhase.Finished, sut.State.Phase);
        VerifyInstalled(Times.Never());
        _client.Verify(c => c.StartAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Cancel_NothingInstalled_StopsWithoutStarting()
    {
        _installed = null;
        var downloading = BlockDownload();
        using var sut = Create();
        sut.Start();
        await downloading;

        sut.Cancel();
        await sut.Running;

        Assert.Equal(LauncherPhase.Stopped, sut.State.Phase);
        _client.Verify(c => c.StartAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task State_WhileDownloading_ShowsVersionsAndProgress()
    {
        var downloading = BlockDownload();
        using var sut = Create();
        sut.Start();
        await downloading;

        var state = sut.State;
        sut.Cancel();
        await sut.Running;

        Assert.Equal((LauncherPhase.Downloading, Old, New), (state.Phase, state.InstalledVersion, state.NewVersion));
        Assert.Equal(0.25f, state.Progress);
        Assert.True(state.CanCancel);
    }

    [Fact]
    public async Task Play_AfterFailure_StartsInstalledClient()
    {
        using var sut = Create();

        sut.Play();
        await sut.Running;

        Assert.Equal(LauncherPhase.Finished, sut.State.Phase);
        _releases.Verify(r => r.GetLatestAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private Task BlockDownload()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _releases
            .Setup(r => r.DownloadAsync(Package, DownloadPath, It.IsAny<IProgress<long>>(), It.IsAny<CancellationToken>()))
            .Returns(async (ReleasePackage _, string _, IProgress<long> progress, CancellationToken cancellationToken) =>
            {
                progress.Report(25);
                started.SetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);
            });
        return started.Task;
    }
}
