namespace MythByte.Launcher.Distribution;

public sealed record ClientPlatform(string RuntimeIdentifier, string ArchiveExtension, string ExecutableName, string PackagePrefix = "MythByte")
{
    public static ClientPlatform Windows { get; } = new("win-x64", ".zip", "MythByte.Client.exe");
    public static ClientPlatform Linux { get; } = new("linux-x64", ".tar.gz", "MythByte.Client");

    public static ClientPlatform Current() => OperatingSystem.IsWindows() ? Windows : Linux;

    public string PackageName(SemanticVersion version) => $"{PackagePrefix}-{version}-{RuntimeIdentifier}{ArchiveExtension}";
}
