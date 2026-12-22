namespace MythByte.MapEditor.Content;

public static class MapTree
{
    public static IReadOnlyList<MapTreeRow> Rows(IReadOnlyList<string> maps, IReadOnlySet<string> collapsed)
    {
        var rows = new List<MapTreeRow>();
        AddFolder(rows, maps, collapsed, string.Empty, 0);
        return rows;
    }

    private static void AddFolder(List<MapTreeRow> rows, IReadOnlyList<string> maps, IReadOnlySet<string> collapsed, string prefix, int depth)
    {
        var inside = maps.Where(m => m.StartsWith(prefix, StringComparison.Ordinal)).Select(m => m[prefix.Length..]).ToList();

        foreach (var folder in inside.Where(m => m.Contains('/')).Select(m => m.Split('/')[0]).Distinct(StringComparer.Ordinal).Order(StringComparer.OrdinalIgnoreCase))
        {
            var path = prefix + folder;
            rows.Add(new MapTreeRow(path, folder, depth, true));
            if (!collapsed.Contains(path))
                AddFolder(rows, maps, collapsed, path + "/", depth + 1);
        }

        foreach (var map in inside.Where(m => !m.Contains('/')).Order(StringComparer.OrdinalIgnoreCase))
            rows.Add(new MapTreeRow(prefix + map, map, depth, false));
    }
}
