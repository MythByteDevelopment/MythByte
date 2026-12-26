using System.Text.Json.Serialization;

namespace MythByte.Launcher.Distribution;

public sealed record GitHubRelease(
    [property: JsonPropertyName("tag_name")] string? TagName,
    [property: JsonPropertyName("assets")] IReadOnlyList<GitHubAsset>? Assets);
