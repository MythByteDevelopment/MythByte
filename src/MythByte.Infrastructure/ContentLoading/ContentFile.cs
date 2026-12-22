using System.Text.Json.Serialization;

namespace MythByte.Infrastructure.ContentLoading;

public class ContentFile<T>
{
    public const int SupportedSchemaVersion = 1;

    [JsonPropertyName("$schema")]
    public string? Schema { get; init; }

    public int? SchemaVersion { get; init; }

    public List<T>? Items { get; init; }
}
