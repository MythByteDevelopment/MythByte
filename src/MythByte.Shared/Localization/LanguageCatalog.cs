using MythByte.Shared.Responses;

namespace MythByte.Shared.Localization;

public sealed class LanguageCatalog(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> languages)
{
    public const string English = "en";

    public static string DefaultDirectory => Path.Combine(AppContext.BaseDirectory, "Languages");

    public IEnumerable<string> Languages => languages.Keys;

    public static LanguageCatalog Load() => Load(DefaultDirectory);

    public static LanguageCatalog Load(string directory) => new(LanguageFileReader.Read(directory));

    public bool Has(string language) => languages.ContainsKey(language);

    public string? Find(string language, string key) =>
        languages.TryGetValue(language, out var texts) ? texts.GetValueOrDefault(key) : null;

    public string InEnglish(TextMessage message) =>
        TextFormatter.Format(Find(English, message.Key) ?? message.Key, message.Arguments);

    public string InEnglish<T>(ApiResponse<T> response) =>
        response.Message ?? InEnglish(new TextMessage(response.MessageKey ?? ApiMessages.UnexpectedError.Key, response.MessageArguments));
}
