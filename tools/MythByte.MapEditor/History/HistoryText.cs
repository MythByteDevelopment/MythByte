using System.Globalization;
using MythByte.MapEditor.Documents;
using MythByte.Shared.Maps;
using MythByte.Shared.World.History;

namespace MythByte.MapEditor.History;

public static class HistoryText
{
    private const string DayFormat = "yyyy-MM-dd";
    private const string MinuteFormat = "yyyy-MM-dd HH:mm";

    public static string Of(WorldChangeSummary change)
    {
        var what = change.Type == WorldChangeType.Created
            ? "Made the map"
            : string.Join(", ", change.Parts.Select(PartOf));
        return $"{WhenAndWho(change.At, change.By)}  {(change.Type == WorldChangeType.TurnedBack ? "Turned back " : string.Empty)}{what}";
    }

    public static string Of(WorldCellChange change)
    {
        if (change.Type == WorldChangeType.Created)
            return $"{WhenAndWho(change.At, change.By)}  Made the map";

        var isObject = change.Layer == MapLayers.Objects;
        var what = change switch
        {
            { Before: null } when isObject => $"placed {change.After}",
            { After: null } when isObject => $"deleted {change.Before}",
            _ when isObject && change.Before == change.After => $"changed {change.After}",
            _ => $"{change.Before ?? "empty"} -> {change.After ?? "empty"}"
        };
        return $"{WhenAndWho(change.At, change.By)}  {change.Layer}: {what}";
    }

    public static string Of(WorldDeletedObject deleted) => $"{deleted.Description}, deleted by {deleted.By ?? "someone"} on {When(deleted.At)}";

    public static string Counts(IEnumerable<EditKey> keys)
    {
        var parts = keys.GroupBy(k => k.Kind).OrderByDescending(g => g.Key).Select(g => Count(g.Count(), g.Key switch
        {
            EditKind.Tile => "tile",
            EditKind.Object => "object",
            _ => "setting"
        })).ToList();
        return parts.Count == 0 ? "nothing" : string.Join(" and ", parts);
    }

    public static string Count(int count, string what) => count == 1 ? $"1 {what}" : $"{count} {what}s";

    public static string Date(DateTime? date) => date?.ToLocalTime().ToString(MinuteFormat, CultureInfo.InvariantCulture) ?? string.Empty;

    public static DateTime? ReadDate(string text, bool isEnd)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        if (DateTime.TryParseExact(text.Trim(), DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var day))
            return (isEnd ? day.AddDays(1) : day).ToUniversalTime();

        return DateTime.TryParseExact(text.Trim(), MinuteFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var minute)
            ? minute.ToUniversalTime()
            : throw new ArgumentException("Type a date like 2026-12-30 or 2026-12-30 19:30.");
    }

    private static string WhenAndWho(DateTime at, string? by) => $"{When(at)}  {by ?? "Unknown"}";

    private static string When(DateTime at) => at.ToLocalTime().ToString("d MMM HH:mm", CultureInfo.InvariantCulture);

    private static string PartOf(WorldChangePart part) => part.Layer switch
    {
        MapLayers.Objects => Count(part.Count, "object"),
        WorldHistorySelection.SettingsLayer => Count(part.Count, "setting"),
        _ => $"{part.Layer} {Count(part.Count, "tile")}"
    };
}
