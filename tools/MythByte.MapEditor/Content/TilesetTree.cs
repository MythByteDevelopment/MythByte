namespace MythByte.MapEditor.Content;

public static class TilesetTree
{
    public static IReadOnlyList<TilesetTreeRow> Rows(IReadOnlyList<PaletteTileset> tilesets, IReadOnlySet<string> collapsed)
    {
        var rows = new List<TilesetTreeRow>();
        AddFolder(rows, tilesets, collapsed, string.Empty, 0);
        return rows;
    }

    private static void AddFolder(List<TilesetTreeRow> rows, IReadOnlyList<PaletteTileset> tilesets, IReadOnlySet<string> collapsed, string folder, int depth)
    {
        var prefix = folder.Length == 0 ? string.Empty : folder + "/";
        var children = tilesets
            .Where(t => t.Folder.Length > prefix.Length && t.Folder.StartsWith(prefix, StringComparison.Ordinal))
            .Select(t => t.Folder[prefix.Length..].Split('/')[0])
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.OrdinalIgnoreCase);

        foreach (var child in children)
        {
            var path = prefix + child;
            rows.Add(new TilesetTreeRow(path, child, depth, null));
            if (!collapsed.Contains(path))
                AddFolder(rows, tilesets, collapsed, path, depth + 1);
        }

        foreach (var tileset in tilesets.Where(t => t.Folder == folder))
            rows.Add(new TilesetTreeRow(prefix + tileset.Tileset.Name, tileset.Tileset.Name, depth, tileset.Tileset));
    }
}
