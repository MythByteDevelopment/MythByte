namespace MythByte.Launcher.Distribution;

public interface IReleaseClient
{
    Task<ClientRelease> GetLatestAsync(CancellationToken cancellationToken);
    Task DownloadAsync(ReleasePackage package, string destination, IProgress<long> progress, CancellationToken cancellationToken);
}
