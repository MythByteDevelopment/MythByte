using System.Text.Json.Serialization;

namespace MythByte.Shared.Localization;

public class LanguageFile
{
    public const int SupportedSchemaVersion = 1;

    [JsonPropertyName("$schema")]
    public string? Schema { get; init; }

    public int? SchemaVersion { get; init; }

    public Dictionary<string, string?>? Texts { get; init; }
}
