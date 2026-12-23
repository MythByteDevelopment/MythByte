namespace MythByte.Shared.Localization;

public sealed record TextMessage(string Key, IReadOnlyDictionary<string, string>? Arguments = null)
{
    public static TextMessage With(string key, params (string Name, object Value)[] arguments) =>
        new(key, arguments.ToDictionary(a => a.Name, a => Convert.ToString(a.Value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty));
}
