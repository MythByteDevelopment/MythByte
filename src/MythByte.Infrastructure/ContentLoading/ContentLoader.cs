using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using MythByte.Infrastructure.Options;
using MythByte.Shared.Localization;

namespace MythByte.Infrastructure.ContentLoading;

public class ContentLoader(IOptions<ContentOptions> options, LanguageCatalog texts) : IContentLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public GameContent Load() => Load(ResolveDirectory(options.Value.Directory), texts);

    public static GameContent Load(string directory, LanguageCatalog texts)
    {
        var errors = new List<string>();

        var skills = ReadItems<SkillContent>(directory, ContentFiles.Skills, errors);
        ValidateItems(ContentFiles.Skills, skills, s => s.Key, (s, location) => s.Validate(location, texts), errors);

        if (errors.Count > 0)
            throw new ContentValidationException(directory, errors);

        return new GameContent { Skills = skills };
    }

    public static string ResolveDirectory(string directory) =>
        Path.IsPathRooted(directory) ? directory : Path.Combine(AppContext.BaseDirectory, directory);

    private static List<T> ReadItems<T>(string directory, string fileName, List<string> errors)
    {
        var path = Path.Combine(directory, fileName);

        if (!File.Exists(path))
        {
            errors.Add($"{fileName}: file is missing.");
            return [];
        }

        ContentFile<T>? file;
        try
        {
            using var stream = File.OpenRead(path);
            file = JsonSerializer.Deserialize<ContentFile<T>>(stream, JsonOptions);
        }
        catch (JsonException exception)
        {
            errors.Add($"{fileName}: {exception.Message}");
            return [];
        }

        if (file is null)
        {
            errors.Add($"{fileName}: file is empty.");
            return [];
        }

        if (file.SchemaVersion is null)
            errors.Add($"{fileName}: schemaVersion is required, expected {ContentFile<T>.SupportedSchemaVersion}.");
        else if (file.SchemaVersion != ContentFile<T>.SupportedSchemaVersion)
            errors.Add($"{fileName}: schemaVersion {file.SchemaVersion} is not supported, expected {ContentFile<T>.SupportedSchemaVersion}.");

        if (file.Items is null)
        {
            errors.Add($"{fileName}: items is required.");
            return [];
        }

        return file.Items;
    }

    private static void ValidateItems<T>(string fileName, List<T> items, Func<T, string?> key, Func<T, string, IEnumerable<string>> validate, List<string> errors)
    {
        var seen = new Dictionary<string, int>();

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];

            if (item is null)
            {
                errors.Add($"{fileName} items[{index}]: item is empty.");
                continue;
            }

            var itemKey = key(item);
            var location = string.IsNullOrWhiteSpace(itemKey) ? $"{fileName} items[{index}]" : $"{fileName} items[{index}] ({itemKey})";

            errors.AddRange(validate(item, location));

            if (string.IsNullOrWhiteSpace(itemKey))
                continue;

            if (seen.TryGetValue(itemKey, out var first))
                errors.Add($"{location}: key '{itemKey}' is already used by items[{first}].");
            else
                seen[itemKey] = index;
        }
    }
}
