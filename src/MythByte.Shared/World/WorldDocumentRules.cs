using System.Text.Json;
using System.Text.RegularExpressions;
using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.World;

public static partial class WorldDocumentRules
{
    public const int MaxMapSize = 500;

    public static TextMessage? NameProblem(string? name) =>
        name is null || name.Length > FieldLimits.WorldDocumentNameMaxLength || !NamePattern().IsMatch(name)
            ? WorldDocumentMessages.NameInvalid
            : null;

    public static TextMessage? ContentProblem(WorldDocumentType type, string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return WorldDocumentMessages.ContentInvalid;
        if (content.Length > FieldLimits.WorldDocumentContentMaxLength)
            return WorldDocumentMessages.ContentSize;

        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return WorldDocumentMessages.ContentInvalid;

            return type == WorldDocumentType.Map && !IsMap(root) ? WorldDocumentMessages.MapInvalid : null;
        }
        catch (JsonException)
        {
            return WorldDocumentMessages.ContentInvalid;
        }
    }

    private static bool IsMap(JsonElement root) =>
        root.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.ValueEquals("map")
        && HasSize(root, "width") && HasSize(root, "height")
        && root.TryGetProperty("layers", out var layers) && layers.ValueKind == JsonValueKind.Array;

    private static bool HasSize(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var size) && size is >= 1 and <= MaxMapSize;

    [GeneratedRegex(@"^[a-z0-9_-]+(/[a-z0-9_-]+)*\z")]
    private static partial Regex NamePattern();
}
