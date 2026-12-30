using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using Moq;
using MythByte.Client;
using MythByte.Client.Updates;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Install;
using MythByte.Launcher.Updates;

namespace MythByte.UnitTests.Launcher;

public sealed class ClientInstallerTests : IDisposable
{
    private static readonly string OldAssembly = typeof(MythByteGame).Assembly.Location;
    private static readonly string NewAssembly = typeof(Mock).Assembly.Location;
    private static readonly SemanticVersion OldVersion = VersionOf(OldAssembly);
    private static readonly SemanticVersion NewVersion = VersionOf(NewAssembly);

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("mythbyte-tests-");
    private readonly InstallPaths _paths;
    private readonly ClientInstaller _sut;

    public ClientInstallerTests()
    {
        _paths = new InstallPaths(Microsoft.Extensions.Options.Options.Create(ReleaseClientTests.Options(Path.Combine(_directory.FullName, "install"))));
        _sut = new ClientInstaller(_paths, ClientPlatform.Windows);
    }

    public void Dispose()
    {
        _sut.Dispose();
        _directory.Delete(recursive: true);
    }

    private static SemanticVersion VersionOf(string assembly) => SemanticVersion.Parse(FileVersionInfo.GetVersionInfo(assembly).ProductVersion)!;

    private static void WriteClient(string directory, string assembly, ClientPlatform platform)
    {
        Directory.CreateDirectory(directory);
        File.Copy(assembly, Path.Combine(directory, "MythByte.Client.dll"));
        File.WriteAllText(Path.Combine(directory, platform.ExecutableName), "client");
    }

    private string Package(string assembly, ClientPlatform platform)
    {
        var source = Path.Combine(_directory.FullName, "package");
        WriteClient(Path.Combine(source, "MythByte"), assembly, platform);
        var package = Path.Combine(_directory.FullName, "package" + platform.ArchiveExtension);

        if (platform == ClientPlatform.Windows)
        {
            ZipFile.CreateFromDirectory(source, package);
            return package;
        }

        using var file = File.Create(package);
        using var gzip = new GZipStream(file, CompressionLevel.Fastest);
        TarFile.CreateFromDirectory(source, gzip, includeBaseDirectory: false);
        return package;
    }

    private static void WritePackagedClient(string directory, string version)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, PackageVersion.FileName), version + "\r\n");
        File.WriteAllText(Path.Combine(directory, ClientPlatform.Windows.ExecutableName), "client");
    }

    [Fact]
    public async Task InstallAsync_SingleFilePackageOverOldClient_InstallsAndCanRollBack()
    {
        WriteClient(_paths.Client, OldAssembly, ClientPlatform.Windows);
        var source = Path.Combine(_directory.FullName, "single");
        WritePackagedClient(Path.Combine(source, "MythByte"), "2.1.0");
        var package = Path.Combine(_directory.FullName, "single.zip");
        ZipFile.CreateFromDirectory(source, package);
        _sut.Prepare();
        Assert.Equal(OldVersion, _sut.InstalledVersion);

        await _sut.InstallAsync(package, new SemanticVersion(2, 1, 0), CancellationToken.None);

        Assert.Equal(new SemanticVersion(2, 1, 0), _sut.InstalledVersion);
        Assert.True(await _sut.RollbackAsync());
        Assert.Equal(OldVersion, _sut.InstalledVersion);
    }

    [Fact]
    public void InstalledVersion_VersionWithoutProgram_IsNull()
    {
        WritePackagedClient(_paths.Client, "2.1.0");
        File.Delete(Path.Combine(_paths.Client, ClientPlatform.Windows.ExecutableName));

        Assert.Null(_sut.InstalledVersion);
    }

    [Fact]
    public void Prepare_NothingInstalled_HasNoVersionAndSavesLauncherPath()
    {
        _sut.Prepare();

        Assert.Null(_sut.InstalledVersion);
        Assert.Equal(Environment.ProcessPath, File.ReadAllText(Path.Combine(_paths.Root, LauncherContract.PathFileName)));
    }

    [Fact]
    public void Prepare_SecondLauncher_ThrowsUpdateException()
    {
        _sut.Prepare();
        using var second = new ClientInstaller(_paths, ClientPlatform.Windows);

        var exception = Assert.Throws<UpdateException>(second.Prepare);

        Assert.Equal("The launcher is already running.", exception.Message);
    }

    [Fact]
    public void Prepare_InterruptedDuringSwap_PutsBackupBack()
    {
        WriteClient(_paths.Backup, OldAssembly, ClientPlatform.Windows);
        Directory.CreateDirectory(_paths.Staging);

        _sut.Prepare();

        Assert.Equal(OldVersion, _sut.InstalledVersion);
        Assert.False(Directory.Exists(_paths.Backup));
        Assert.False(Directory.Exists(_paths.Staging));
    }

    [Fact]
    public async Task InstallAsync_FirstInstall_InstallsClient()
    {
        _sut.Prepare();

        await _sut.InstallAsync(Package(NewAssembly, ClientPlatform.Windows), NewVersion, CancellationToken.None);

        Assert.Equal(NewVersion, _sut.InstalledVersion);
        Assert.False(Directory.Exists(_paths.Staging));
    }

    [Fact]
    public async Task InstallAsync_TarGz_InstallsClient()
    {
        using var sut = new ClientInstaller(_paths, ClientPlatform.Linux);
        sut.Prepare();

        await sut.InstallAsync(Package(NewAssembly, ClientPlatform.Linux), NewVersion, CancellationToken.None);

        Assert.Equal(NewVersion, sut.InstalledVersion);
    }

    [Fact]
    public async Task InstallAsync_OlderClientInstalled_KeepsBackupUntilCommit()
    {
        WriteClient(_paths.Client, OldAssembly, ClientPlatform.Windows);
        _sut.Prepare();

        await _sut.InstallAsync(Package(NewAssembly, ClientPlatform.Windows), NewVersion, CancellationToken.None);

        Assert.True(Directory.Exists(_paths.Backup));
        _sut.Commit();
        Assert.False(Directory.Exists(_paths.Backup));
        Assert.Equal(NewVersion, _sut.InstalledVersion);
    }

    [Fact]
    public async Task InstallAsync_UnreadablePackage_KeepsOldClient()
    {
        WriteClient(_paths.Client, OldAssembly, ClientPlatform.Windows);
        _sut.Prepare();
        var package = Path.Combine(_directory.FullName, "broken.zip");
        await File.WriteAllTextAsync(package, "not a zip");

        await Assert.ThrowsAsync<UpdateException>(() => _sut.InstallAsync(package, NewVersion, CancellationToken.None));

        Assert.Equal(OldVersion, _sut.InstalledVersion);
    }

    [Fact]
    public async Task InstallAsync_OtherVersionInPackage_KeepsOldClient()
    {
        WriteClient(_paths.Client, OldAssembly, ClientPlatform.Windows);
        _sut.Prepare();

        await Assert.ThrowsAsync<UpdateException>(() => _sut.InstallAsync(Package(NewAssembly, ClientPlatform.Windows), new SemanticVersion(99, 0, 0), CancellationToken.None));

        Assert.Equal(OldVersion, _sut.InstalledVersion);
    }

    [Fact]
    public async Task RollbackAsync_AfterInstall_PutsOldClientBack()
    {
        WriteClient(_paths.Client, OldAssembly, ClientPlatform.Windows);
        _sut.Prepare();
        await _sut.InstallAsync(Package(NewAssembly, ClientPlatform.Windows), NewVersion, CancellationToken.None);

        var restored = await _sut.RollbackAsync();

        Assert.True(restored);
        Assert.Equal(OldVersion, _sut.InstalledVersion);
    }

    [Fact]
    public async Task RollbackAsync_FirstInstall_ReturnsFalseAndKeepsClient()
    {
        _sut.Prepare();
        await _sut.InstallAsync(Package(NewAssembly, ClientPlatform.Windows), NewVersion, CancellationToken.None);

        var restored = await _sut.RollbackAsync();

        Assert.False(restored);
        Assert.Equal(NewVersion, _sut.InstalledVersion);
    }
}
