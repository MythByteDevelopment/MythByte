using System.Security.Cryptography;
using System.Text;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Options;
using MythByte.Launcher.Updates;

namespace MythByte.UnitTests.Launcher;

public sealed class ReleaseClientTests : IDisposable
{
    private const string LatestUrl = "https://api.test/repos/Owner/Repo/releases/latest";
    private const string FileName = "MythByte-1.2.3-linux-x64.tar.gz";
    private static readonly byte[] Content = Encoding.UTF8.GetBytes(new string('x', 200_000));

    private readonly StubReleaseHandler _handler = new();
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("mythbyte-tests-");
    private readonly string _destination;
    private readonly ReleasePackage _package = new(FileName, Content.Length, new Uri("https://files.test/package"), new Uri("https://files.test/checksum"));
    private readonly ReleaseClient _sut;

    public ReleaseClientTests()
    {
        _destination = Path.Combine(_directory.FullName, FileName);
        _sut = new ReleaseClient(new HttpClient(_handler) { BaseAddress = new Uri("https://api.test/") }, ClientPlatform.Linux, Microsoft.Extensions.Options.Options.Create(Options()));
    }

    public void Dispose() => _directory.Delete(recursive: true);

    public static LauncherOptions Options(string installDirectory = "", int stallTimeoutSeconds = 5) => new()
    {
        WindowWidth = 960,
        WindowHeight = 540,
        ApiBaseUrl = "https://api.test/",
        Repository = "Owner/Repo",
        InstallDirectory = installDirectory,
        RequestTimeoutSeconds = 5,
        StallTimeoutSeconds = stallTimeoutSeconds,
        StartCheckSeconds = 1,
        ClientExitTimeoutSeconds = 1
    };

    private static string Asset(string name) => $$"""{"name":"{{name}}","size":42,"browser_download_url":"https://files.test/{{name}}"}""";

    private void RespondLatest(string tag, params string[] assets) =>
        _handler.Respond(LatestUrl, new StringContent($$"""{"tag_name":"{{tag}}","assets":[{{string.Join(',', assets.Select(Asset))}}]}"""));

    private static string Hash(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));

    private Task DownloadAsync(CancellationToken cancellationToken = default) => _sut.DownloadAsync(_package, _destination, new Progress(), cancellationToken);

    [Fact]
    public async Task GetLatestAsync_PackageForPlatform_ReturnsPackageAndChecksum()
    {
        RespondLatest("v1.2.3", "MythByte-1.2.3-win-x64.zip", "MythByte-Launcher-1.2.3-linux-x64.tar.gz", FileName, FileName + ".sha256");

        var release = await _sut.GetLatestAsync(CancellationToken.None);

        Assert.Equal("1.2.3", release.Version.ToString());
        Assert.Equal(new ReleasePackage(FileName, 42, new Uri("https://files.test/" + FileName), new Uri($"https://files.test/{FileName}.sha256")), release.Package);
    }

    [Fact]
    public async Task GetLatestAsync_ChecksumNotUploadedYet_HasNoPackage()
    {
        RespondLatest("v1.2.3", FileName);

        var release = await _sut.GetLatestAsync(CancellationToken.None);

        Assert.Null(release.Package);
    }

    [Fact]
    public async Task GetLatestAsync_InvalidTag_ThrowsUpdateException()
    {
        RespondLatest("nightly");

        await Assert.ThrowsAsync<UpdateException>(() => _sut.GetLatestAsync(CancellationToken.None));
    }

    [Fact]
    public async Task GetLatestAsync_NoInternet_ThrowsUpdateException()
    {
        _handler.Throw(LatestUrl, new HttpRequestException());

        await Assert.ThrowsAsync<UpdateException>(() => _sut.GetLatestAsync(CancellationToken.None));
    }

    [Fact]
    public async Task DownloadAsync_MatchingChecksum_WritesFileAndReportsProgress()
    {
        var progress = new Progress();
        _handler.Respond("https://files.test/checksum", new StringContent($"{Hash(Content)}  {FileName}\n"));
        _handler.Respond("https://files.test/package", new ByteArrayContent(Content));

        await _sut.DownloadAsync(_package, _destination, progress, CancellationToken.None);

        Assert.Equal(Content, await File.ReadAllBytesAsync(_destination));
        Assert.Equal(Content.Length, progress.Last);
    }

    [Fact]
    public async Task DownloadAsync_OtherChecksum_ThrowsUpdateException()
    {
        _handler.Respond("https://files.test/checksum", new StringContent($"{Hash([1, 2, 3])}  {FileName}\n"));
        _handler.Respond("https://files.test/package", new ByteArrayContent(Content));

        var exception = await Assert.ThrowsAsync<UpdateException>(() => DownloadAsync());

        Assert.Contains("damaged", exception.Message);
    }

    [Fact]
    public async Task DownloadAsync_InvalidChecksumFile_ThrowsWithoutDownloading()
    {
        _handler.Respond("https://files.test/checksum", new StringContent("<html>"));

        await Assert.ThrowsAsync<UpdateException>(() => DownloadAsync());

        Assert.False(File.Exists(_destination));
    }

    [Fact]
    public async Task DownloadAsync_Cancelled_ThrowsOperationCanceled()
    {
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => DownloadAsync(cancel.Token));
    }

    [Fact]
    public async Task DownloadAsync_DownloadStalls_ThrowsUpdateException()
    {
        var sut = new ReleaseClient(new HttpClient(_handler), ClientPlatform.Linux, Microsoft.Extensions.Options.Options.Create(Options(stallTimeoutSeconds: 1)));
        _handler.Respond("https://files.test/checksum", new StringContent($"{Hash(Content)}  {FileName}\n"));
        _handler.Respond("https://files.test/package", new StreamContent(new StalledStream()));

        await Assert.ThrowsAsync<UpdateException>(() => sut.DownloadAsync(_package, _destination, new Progress(), CancellationToken.None));
    }

    private sealed class Progress : IProgress<long>
    {
        public long Last { get; private set; }

        public void Report(long value) => Last = value;
    }

    private sealed class StalledStream : MemoryStream
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
    }
}
