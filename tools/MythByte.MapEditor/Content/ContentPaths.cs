using Microsoft.Extensions.Options;
using MythByte.MapEditor.Options;

namespace MythByte.MapEditor.Content;

public class ContentPaths
{
    public ContentPaths(IOptions<MapEditorOptions> options)
    {
        var settings = options.Value;
        var starts = new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };

        if (Find(settings.ContentDirectory, starts) is { } root)
        {
            Root = root;
            var repository = Path.IsPathRooted(settings.ContentDirectory)
                ? Root
                : Path.GetFullPath(Path.Combine(Root, string.Join('/', settings.ContentDirectory.Split('/', '\\', StringSplitOptions.RemoveEmptyEntries).Select(_ => ".."))));
            Stamps = Path.GetFullPath(Path.Combine(repository, settings.StampsDirectory));
            return;
        }

        Root = Path.Combine(AppContext.BaseDirectory, "Content");
        if (!Directory.Exists(Root))
            throw new DirectoryNotFoundException($"Content folder '{settings.ContentDirectory}' was not found in the current folder or any folder above it. Run the editor from the repository or set MapEditor:ContentDirectory.");

        Stamps = EditorFolders.Stamps;
        IncludedStamps = Path.Combine(AppContext.BaseDirectory, "Stamps");
    }

    private ContentPaths(string root, string stamps, string? includedStamps)
    {
        Root = root;
        Stamps = stamps;
        IncludedStamps = includedStamps;
    }

    public string Root { get; }
    public string Maps => Path.Combine(Root, "Maps");
    public string Tilesets => Path.Combine(Root, "Tilesets");
    public string Sprites => Path.Combine(Root, "Sprites");
    public string Stamps { get; }
    public string? IncludedStamps { get; }

    public ContentPaths With(string stamps, string includedStamps) => new(Root, stamps, includedStamps);

    private static string? Find(string directory, IEnumerable<string> starts)
    {
        if (Path.IsPathRooted(directory))
            return Directory.Exists(directory) ? Path.GetFullPath(directory) : null;

        foreach (var start in starts)
        {
            for (var current = new DirectoryInfo(start); current is not null; current = current.Parent)
            {
                var candidate = Path.Combine(current.FullName, directory);
                if (Directory.Exists(candidate))
                    return Path.GetFullPath(candidate);
            }
        }

        return null;
    }
}
