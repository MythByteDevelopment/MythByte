namespace MythByte.Launcher.Distribution;

public sealed record ReleasePackage(string FileName, long Size, Uri Url, Uri ChecksumUrl);
