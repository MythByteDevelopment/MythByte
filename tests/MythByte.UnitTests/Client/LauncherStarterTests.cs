using MythByte.Client.Updates;

namespace MythByte.UnitTests.Client;

public sealed class LauncherStarterTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("mythbyte-tests-");
    private readonly LauncherStarter _sut;

    public LauncherStarterTests()
    {
        var client = _root.CreateSubdirectory("client");
        _sut = new LauncherStarter(client.FullName + Path.DirectorySeparatorChar);
    }

    public void Dispose() => _root.Delete(recursive: true);

    private void WritePath(string path) => File.WriteAllText(Path.Combine(_root.FullName, LauncherContract.PathFileName), path);

    [Fact]
    public void LauncherPath_FileNextToClientFolder_ReturnsLauncher()
    {
        var launcher = Path.Combine(_root.FullName, "launcher.exe");
        File.WriteAllText(launcher, string.Empty);
        WritePath(launcher + Environment.NewLine);

        Assert.True(_sut.IsAvailable);
        Assert.Equal(launcher, _sut.LauncherPath);
    }

    [Fact]
    public void TryStart_NoPathFile_ReturnsFalse()
    {
        Assert.False(_sut.IsAvailable);
        Assert.False(_sut.TryStart());
    }

    [Fact]
    public void TryStart_LauncherWasDeleted_ReturnsFalse()
    {
        WritePath(Path.Combine(_root.FullName, "missing.exe"));

        Assert.False(_sut.IsAvailable);
        Assert.False(_sut.TryStart());
    }
}
