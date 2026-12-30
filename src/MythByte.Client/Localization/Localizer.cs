using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MythByte.Client.Rendering.Fonts;
using MythByte.Shared.Localization;

namespace MythByte.Client.Localization;

public class Localizer : ILocalizer
{
    private readonly LanguageCatalog _catalog;
    private readonly ILogger<Localizer> _logger;
    private readonly ConcurrentDictionary<string, bool> _reported = new();

    public Localizer(LanguageCatalog catalog, string language, ILogger<Localizer> logger)
    {
        _catalog = catalog;
        _logger = logger;
        Language = language;

        if (catalog.Has(Language))
            return;

        logger.LogWarning("Language {Language} has no language files, using {Fallback}. Available: {Languages}", Language, LanguageCatalog.English, string.Join(", ", catalog.Languages));
        Language = LanguageCatalog.English;
    }

    public string Language { get; }

    public string Get(string key, params (string Name, object Value)[] arguments) =>
        Get(arguments.Length == 0 ? new TextMessage(key) : TextMessage.With(key, arguments));

    public string Get(TextMessage message, string? fallback = null)
    {
        var text = _catalog.Find(Language, message.Key);
        if (text is null)
        {
            ReportMissing(message.Key);
            text = _catalog.Find(LanguageCatalog.English, message.Key);
        }

        return text is null
            ? TextMarkers.Remove(fallback ?? message.Key)
            : TextFormatter.Format(TextMarkers.Parse(text), message.Arguments?.ToDictionary(a => a.Key, a => TextMarkers.Remove(a.Value)));
    }

    private void ReportMissing(string key)
    {
        if (_reported.TryAdd(key, true))
            _logger.LogWarning("Text {Key} is missing in language {Language}", key, Language);
    }
}
