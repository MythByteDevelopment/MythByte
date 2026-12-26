using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MythByte.Launcher.Options;
using MythByte.Launcher.Updates;

namespace MythByte.Launcher.Distribution;

public class ReleaseClient(HttpClient http, ClientPlatform platform, IOptions<LauncherOptions> options) : IReleaseClient
{
    private const int BufferSize = 81920;
    private const string CheckFailed = "Could not check for updates. Check your internet connection.";
    private const string DownloadFailed = "The download failed. Check your internet connection and disk space.";

    private readonly TimeSpan _stallTimeout = TimeSpan.FromSeconds(options.Value.StallTimeoutSeconds);

    public async Task<ClientRelease> GetLatestAsync(CancellationToken cancellationToken)
    {
        var release = await GuardAsync(
            () => http.GetFromJsonAsync<GitHubRelease>($"repos/{options.Value.Repository}/releases/latest", cancellationToken),
            CheckFailed,
            cancellationToken).ConfigureAwait(false);

        var version = SemanticVersion.Parse(release?.TagName) ?? throw new UpdateException(CheckFailed);
        var fileName = platform.PackageName(version);
        var package = release!.Assets?.FirstOrDefault(asset => asset.Name == fileName);
        var checksum = release.Assets?.FirstOrDefault(asset => asset.Name == fileName + ".sha256");

        return new ClientRelease(version, package is null || checksum is null ? null : new ReleasePackage(fileName, package.Size, package.Url, checksum.Url));
    }

    public async Task DownloadAsync(ReleasePackage package, string destination, IProgress<long> progress, CancellationToken cancellationToken)
    {
        var checksum = await GuardAsync(() => http.GetStringAsync(package.ChecksumUrl, cancellationToken), DownloadFailed, cancellationToken).ConfigureAwait(false);
        var expectedHash = PackageChecksum.Read(checksum, package.FileName) ?? throw new UpdateException("The checksum of the update is not valid.");

        await GuardAsync(async () =>
        {
            await CopyAsync(package.Url, destination, progress, cancellationToken).ConfigureAwait(false);
            return true;
        }, DownloadFailed, cancellationToken).ConfigureAwait(false);

        if (!await PackageChecksum.MatchesAsync(destination, expectedHash, cancellationToken).ConfigureAwait(false))
            throw new UpdateException("The download is damaged and was not installed.");
    }

    private async Task CopyAsync(Uri url, string destination, IProgress<long> progress, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using var target = File.Create(destination);
        var buffer = new byte[BufferSize];
        var total = 0L;

        while (true)
        {
            stall.CancelAfter(_stallTimeout);
            var read = await source.ReadAsync(buffer, stall.Token).ConfigureAwait(false);
            if (read == 0)
                return;

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            total += read;
            progress.Report(total);
        }
    }

    private static async Task<T> GuardAsync<T>(Func<Task<T>> action, string message, CancellationToken cancellationToken)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new UpdateException(message, exception);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or UnauthorizedAccessException or JsonException)
        {
            throw new UpdateException(message, exception);
        }
    }
}
