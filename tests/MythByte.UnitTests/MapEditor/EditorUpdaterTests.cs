using System.Formats.Tar;
using System.IO.Compression;
using Moq;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Updates;
using MythByte.MapEditor.Updates;
using MythByte.Shared.Versioning;

namespace MythByte.UnitTests.MapEditor;

public sealed class EditorUpdaterTests : IDisposable
{
    private static readonly SemanticVersion Built = SemanticVersion.Parse(AppVersion.Of(typeof(EditorUpdater).Assembly))!;
    private static readonly SemanticVersion Older = new(0, 0, 0, "alpha");

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("mythbyte-tests-");
    private readonly ClientPlatform _platform = EditorPackage.CurrentPlatform();
    private readonly EditorPackage _package;
    private readonly Mock<IReleaseClient> _releases = new();
    private readonly Mock<IEditorProcess> _process = new();
    private readonly string _installed;

    public EditorUpdaterTests()
    {
        _package = new EditorPackage(_platform);
        _installed = WriteEditor("installed", "old");
        _process.Setup(p => p.WaitForExitAsync(It.IsAny<int>())).ReturnsAsync(true);
    }

    public void Dispose() => _directory.Delete(true);

    private string WriteEditor(string folder, string content)
    {
        var path = Path.Combine(_directory.FullName, folder);
        Directory.CreateDirectory(Path.Combine(path, "Content", "Tilesets"));
        File.WriteAllText(Path.Combine(path, _platform.ExecutableName), content);
        File.Copy(typeof(EditorUpdater).Assembly.Location, Path.Combine(path, "MythByte.MapEditor.dll"));
        File.WriteAllText(Path.Combine(path, "Content", "Tilesets", content + ".tsj"), content);
        return path;
    }

    private EditorUpdater Create(SemanticVersion? version) =>
        new(_releases.Object, _package, _process.Object, new UpdatePaths(_installed, Path.Combine(_directory.FullName, "work")), version);

    private void Release(SemanticVersion version, bool hasPackage = true) =>
        _releases.Setup(r => r.GetLatestAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ClientRelease(version, hasPackage ? new ReleasePackage("package" + _platform.ArchiveExtension, 200, new Uri("https://x.test/a"), new Uri("https://x.test/b")) : null));

    private void PackageContains(string editor) =>
        _releases.Setup(r => r.DownloadAsync(It.IsAny<ReleasePackage>(), It.IsAny<string>(), It.IsAny<IProgress<long>>(), It.IsAny<CancellationToken>()))
            .Returns<ReleasePackage, string, IProgress<long>, CancellationToken>((_, destination, progress, _) =>
            {
                progress.Report(100);
                var root = Path.Combine(_directory.FullName, "pack");
                Directory.CreateDirectory(root);
                Directory.Move(editor, Path.Combine(root, EditorPackage.Folder));
                if (_platform.ArchiveExtension == ".zip")
                {
                    ZipFile.CreateFromDirectory(root, destination);
                    return Task.CompletedTask;
                }

                using var file = File.Create(destination);
                using var gzip = new GZipStream(file, CompressionLevel.Fastest);
                TarFile.CreateFromDirectory(root, gzip, false);
                return Task.CompletedTask;
            });

    [Theory]
    [InlineData("1.1.0", UpdatePhase.Available)]
    [InlineData("1.0.0", UpdatePhase.None)]
    [InlineData("0.9.0", UpdatePhase.None)]
    public async Task Start_LatestRelease_OffersOnlyNewerVersions(string latest, UpdatePhase expected)
    {
        Release(SemanticVersion.Parse(latest)!);
        using var sut = Create(new SemanticVersion(1, 0, 0));

        sut.Start();
        await sut.Running;

        Assert.Equal(expected, sut.State.Phase);
    }

    [Fact]
    public async Task Start_ReleaseWithoutMapEditor_OffersNothing()
    {
        Release(new SemanticVersion(2, 0, 0), hasPackage: false);
        using var sut = Create(new SemanticVersion(1, 0, 0));

        sut.Start();
        await sut.Running;

        Assert.Equal(UpdatePhase.None, sut.State.Phase);
    }

    [Fact]
    public async Task Start_NoInternet_KeepsWorking()
    {
        _releases.Setup(r => r.GetLatestAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new UpdateException("offline"));
        using var sut = Create(new SemanticVersion(1, 0, 0));

        sut.Start();
        await sut.Running;

        Assert.Equal(UpdatePhase.None, sut.State.Phase);
    }

    [Fact]
    public async Task Start_LocalBuild_NeverChecks()
    {
        using var sut = Create(new SemanticVersion(0, 0, 0, "dev"));

        sut.Start();
        await sut.Running;

        _releases.Verify(r => r.GetLatestAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Install_ValidPackage_StartsTheNewVersionToReplaceThisOne()
    {
        Release(Built);
        PackageContains(WriteEditor("new", "new"));
        using var sut = Create(Older);
        sut.Start();
        await sut.Running;

        sut.Install();
        await sut.Running;

        Assert.Equal(UpdatePhase.Restarting, sut.State.Phase);
        _process.Verify(p => p.Start(It.Is<string>(e => File.ReadAllText(e) == "new"), It.Is<IReadOnlyList<string>>(a => UpdateArguments.Parse(a).InstallTo == _installed && UpdateArguments.Parse(a).ProcessId == Environment.ProcessId)), Times.Once);
    }

    [Fact]
    public async Task Install_PackageWithOtherVersion_FailsAndStartsNothing()
    {
        Release(new SemanticVersion(99, 0, 0));
        PackageContains(WriteEditor("new", "new"));
        using var sut = Create(new SemanticVersion(1, 0, 0));
        sut.Start();
        await sut.Running;

        sut.Install();
        await sut.Running;

        Assert.Equal(UpdatePhase.Failed, sut.State.Phase);
        _process.Verify(p => p.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>()), Times.Never);
    }

    [Fact]
    public async Task Installer_OldEditorClosed_ReplacesFolderKeepsBackupAndStarts()
    {
        var source = WriteEditor("new", "new");

        await new UpdateInstaller(_package, _process.Object).RunAsync(source, new UpdateArguments(_installed + Path.DirectorySeparatorChar, 5));

        Assert.Equal("new", File.ReadAllText(_package.ExecutableIn(_installed)));
        Assert.False(File.Exists(Path.Combine(_installed, "Content", "Tilesets", "old.tsj")));
        Assert.Equal("old", File.ReadAllText(_package.ExecutableIn(_installed + ".old")));
        _process.Verify(p => p.Start(It.IsAny<string>(), It.Is<IReadOnlyList<string>>(a => a.Count == 0)), Times.Once);
    }

    [Fact]
    public async Task Installer_OldEditorStillOpen_KeepsItAndReportsTheProblem()
    {
        _process.Setup(p => p.WaitForExitAsync(5)).ReturnsAsync(false);

        await new UpdateInstaller(_package, _process.Object).RunAsync(WriteEditor("new", "new"), new UpdateArguments(_installed, 5));

        Assert.Equal("old", File.ReadAllText(_package.ExecutableIn(_installed)));
        _process.Verify(p => p.Start(It.IsAny<string>(), It.Is<IReadOnlyList<string>>(a => UpdateArguments.Parse(a).Problem != null)), Times.Once);
    }

    [Fact]
    public async Task Replace_FolderWithoutMapEditor_IsRefused()
    {
        var other = _directory.CreateSubdirectory("documents").FullName;

        await Assert.ThrowsAsync<UpdateException>(() => _package.ReplaceAsync(_installed, other));

        Assert.True(Directory.Exists(other));
    }
}
