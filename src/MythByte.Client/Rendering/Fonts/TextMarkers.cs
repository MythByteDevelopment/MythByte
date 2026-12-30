using System.Text;
using System.Text.RegularExpressions;

namespace MythByte.Client.Rendering.Fonts;

public static partial class TextMarkers
{
    public const char BoldStart = '\uE000';
    public const char BoldEnd = '\uE001';
    private const char FirstMarker = '\uE000';
    private const char LastMarker = '\uE0FF';

    private static readonly Dictionary<string, char> Markers = new()
    {
        ["b"] = BoldStart,
        ["/b"] = BoldEnd,
        ["coin"] = '\uE010',
        ["heart"] = '\uE011',
        ["star"] = '\uE012',
        ["left"] = '\uE013',
        ["right"] = '\uE014',
        ["up"] = '\uE015',
        ["down"] = '\uE016'
    };

    public static IEnumerable<string> Icons => Markers.Keys.Where(name => name is not ("b" or "/b"));

    public static bool IsMarker(char character) => character is >= FirstMarker and <= LastMarker;

    public static Rune? FindIcon(string name) =>
        Markers.TryGetValue(name, out var marker) && marker is not (BoldStart or BoldEnd) ? new Rune(marker) : null;

    public static string Parse(string text) =>
        MarkerPattern().Replace(Remove(text), match => Markers.TryGetValue(match.Groups[1].Value, out var marker) ? marker.ToString() : match.Value);

    public static string Remove(string text) =>
        text.Any(IsMarker) ? string.Concat(text.Where(character => !IsMarker(character))) : text;

    [GeneratedRegex(@"\[(/?[a-z]+)\]")]
    private static partial Regex MarkerPattern();
}
