using System.Security.Cryptography;

namespace MythByte.Launcher.Distribution;

public static class PackageChecksum
{
    private const int HashLength = 64;

    public static string? Read(string content, string fileName)
    {
        foreach (var line in content.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 2 && parts[0].Length == HashLength && parts[0].All(char.IsAsciiHexDigit) && parts[1].TrimStart('*') == fileName)
                return parts[0];
        }

        return null;
    }

    public static async Task<bool> MatchesAsync(string path, string expectedHash, CancellationToken cancellationToken)
    {
        await using var file = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(file, cancellationToken).ConfigureAwait(false);

        return string.Equals(Convert.ToHexString(hash), expectedHash, StringComparison.OrdinalIgnoreCase);
    }
}
