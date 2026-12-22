using System.Text.RegularExpressions;

namespace MythByte.MapEditor.Content;

public partial class MapLibrary(ContentPaths paths)
{
    public const string Extension = ".tmj";
    public const int MaxSize = 500;

    public IReadOnlyList<string> List()
    {
        if (!Directory.Exists(paths.Maps))
            return [];

        return Directory.EnumerateFiles(paths.Maps, "*" + Extension, SearchOption.AllDirectories)
            .Select(NameOf)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public string PathOf(string name) => Path.GetFullPath(Path.Combine(paths.Maps, name + Extension));

    public string NameOf(string path) => Path.ChangeExtension(Path.GetRelativePath(paths.Maps, path), null).Replace('\\', '/');

    public string PathForNew(string name, int width, int height)
    {
        if (!ValidName().IsMatch(name))
            throw new ArgumentException("Use lower case letters, digits, - and _ in the file name; / makes a folder.");

        if (width is < 1 or > MaxSize || height is < 1 or > MaxSize)
            throw new ArgumentException($"Width and height must be 1 to {MaxSize} tiles.");

        var path = PathOf(name);
        if (File.Exists(path))
            throw new ArgumentException($"Map '{name}' already exists.");

        return path;
    }

    [GeneratedRegex(@"^[a-z0-9_-]+(/[a-z0-9_-]+)*\z")]
    private static partial Regex ValidName();
}
