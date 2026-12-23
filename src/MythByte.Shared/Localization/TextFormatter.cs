using System.Text.RegularExpressions;

namespace MythByte.Shared.Localization;

public static partial class TextFormatter
{
    public static string Format(string text, IReadOnlyDictionary<string, string>? arguments)
    {
        if (arguments is null || arguments.Count == 0)
            return text;

        return PlaceholderPattern().Replace(text, match => arguments.GetValueOrDefault(match.Groups[1].Value, match.Value));
    }

    [GeneratedRegex(@"\{([A-Za-z0-9_]+)\}")]
    private static partial Regex PlaceholderPattern();
}
