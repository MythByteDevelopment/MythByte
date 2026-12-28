using System.Text.Json.Serialization;

namespace MythByte.Launcher.Distribution;

public sealed record GitHubAsset(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("size")] long Size,
    [property: JsonPropertyName("browser_download_url")] Uri Url);
