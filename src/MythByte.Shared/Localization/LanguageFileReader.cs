using System.Text.Json;
using System.Text.Json.Serialization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.Localization;

public static class LanguageFileReader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        AllowDuplicateProperties = false
    };

    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Read(string directory)
    {
        var languages = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();

        if (Directory.Exists(directory))
        {
            foreach (var folder in Directory.GetDirectories(directory).Order(StringComparer.Ordinal))
                languages[Path.GetFileName(folder)] = ReadLanguage(folder, errors);
        }

        if (!languages.ContainsKey(LanguageCatalog.English))
            errors.Add($"{LanguageCatalog.English}: folder is missing.");

        if (errors.Count > 0)
            throw new LanguageFileException(directory, errors);

        return languages;
    }

    private static Dictionary<string, string> ReadLanguage(string folder, List<string> errors)
    {
        var texts = new Dictionary<string, string>();
        var sources = new Dictionary<string, string>();

        foreach (var path in Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal))
        {
            var name = $"{Path.GetFileName(folder)}/{Path.GetFileName(path)}";

            foreach (var (key, text) in ReadTexts(path, name, errors))
            {
                if (!TextKeyRules.KeyPattern().IsMatch(key))
                    errors.Add($"{name}: key '{key}' must be lower case words with a dot between them, for example login.title.");
                else if (key.Length > FieldLimits.TextKeyMaxLength)
                    errors.Add($"{name}: key '{key}' is longer than {FieldLimits.TextKeyMaxLength} characters.");
                else if (string.IsNullOrWhiteSpace(text))
                    errors.Add($"{name}: text of '{key}' is empty.");
                else if (!sources.TryAdd(key, name))
                    errors.Add($"{name}: key '{key}' is already used in {sources[key]}.");
                else
                    texts[key] = text;
            }
        }

        return texts;
    }

    private static Dictionary<string, string?> ReadTexts(string path, string name, List<string> errors)
    {
        LanguageFile? file;
        try
        {
            using var stream = File.OpenRead(path);
            file = JsonSerializer.Deserialize<LanguageFile>(stream, JsonOptions);
        }
        catch (JsonException exception)
        {
            errors.Add($"{name}: {exception.Message}");
            return [];
        }

        if (file?.SchemaVersion != LanguageFile.SupportedSchemaVersion)
            errors.Add($"{name}: schemaVersion must be {LanguageFile.SupportedSchemaVersion}.");
        if (file?.Texts is null)
            errors.Add($"{name}: texts is required.");

        return file?.Texts ?? [];
    }
}
