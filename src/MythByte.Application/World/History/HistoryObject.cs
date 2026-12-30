namespace MythByte.Application.World.History;

public sealed record HistoryObject(
    string Layer,
    string Type,
    string Name,
    double X,
    double Y,
    double Width,
    double Height,
    SortedDictionary<string, string> Properties,
    HistoryTile? Tile)
{
    public static string Describe(string json, int x, int y)
    {
        var value = HistoryJson.Read<HistoryObject>(json);

        return string.IsNullOrEmpty(value.Name) ? $"{value.Type} at {x}, {y}" : $"{value.Type} '{value.Name}' at {x}, {y}";
    }
}
