using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Content;

public class SpriteLibrary(ContentPaths paths)
{
    public IReadOnlyList<SpriteFile> Sprites { get; private set; } = [];

    public void Refresh()
    {
        Sprites = !Directory.Exists(paths.Sprites)
            ? []
            : Directory.EnumerateFiles(paths.Sprites, "*.png", SearchOption.AllDirectories)
                .Select(TryRead)
                .OfType<SpriteFile>()
                .OrderBy(s => s.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();
    }

    public SpriteFile? Find(string? key) => key is null ? null : Sprites.FirstOrDefault(s => s.Key == key);

    private SpriteFile? TryRead(string path)
    {
        try
        {
            var (width, height) = TiledTilesetWriter.ReadPngSize(path);
            return new SpriteFile(Path.GetRelativePath(paths.Sprites, path).Replace('\\', '/'), Path.GetFullPath(path), width, height);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
