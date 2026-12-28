namespace MythByte.Launcher.Distribution;

public sealed record ClientRelease(SemanticVersion Version, ReleasePackage? Package);
