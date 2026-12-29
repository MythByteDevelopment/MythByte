namespace MythByte.Launcher.Distribution;

public sealed record ReleaseSource(string Repository, TimeSpan StallTimeout);
