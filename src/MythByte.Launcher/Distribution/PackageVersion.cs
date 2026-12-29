using System.Diagnostics;

namespace MythByte.Launcher.Distribution;

public static class PackageVersion
{
    public const string FileName = "version.txt";

    public static SemanticVersion? Read(string folder, string assemblyName)
    {
        var versionFile = Path.Combine(folder, FileName);
        if (File.Exists(versionFile))
            return SemanticVersion.Parse(File.ReadAllText(versionFile));

        var assembly = Path.Combine(folder, assemblyName);

        return File.Exists(assembly) ? SemanticVersion.Parse(FileVersionInfo.GetVersionInfo(assembly).ProductVersion) : null;
    }
}
