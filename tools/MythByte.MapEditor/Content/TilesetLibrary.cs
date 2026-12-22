using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Content;

public class TilesetLibrary(ContentPaths paths)
{
    public const string MarkersPath = "Markers/markers.tsj";
    public const string CollisionTile = "collision";
    public const string EncounterTile = "encounter";

    public IReadOnlyList<PaletteTileset> Tilesets { get; private set; } = [];
    public IReadOnlyList<string> Problems { get; private set; } = [];

    public void Refresh()
    {
        var problems = new List<string>();
        var tilesets = new List<PaletteTileset>();

        if (Directory.Exists(paths.Tilesets))
        {
            CreateMissingTilesets(problems);
            foreach (var path in Directory.EnumerateFiles(paths.Tilesets, "*" + TiledTilesetWriter.Extension, SearchOption.AllDirectories))
                Load(path, tilesets, problems);
        }

        Tilesets = tilesets
            .OrderBy(t => t.Folder, StringComparer.OrdinalIgnoreCase)
            .ThenBy(t => t.Tileset.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        Problems = problems;
    }

    public Tileset? Find(string sourcePath) => Tilesets.FirstOrDefault(t => t.Tileset.SourcePath == sourcePath)?.Tileset;

    public string PathOf(string relativePath) => Path.GetFullPath(Path.Combine(paths.Tilesets, relativePath));

    public string RelativePathOf(string sourcePath) => Path.GetRelativePath(paths.Tilesets, sourcePath).Replace('\\', '/');

    public TileRef Marker(string layer)
    {
        var tileName = layer == MapLayers.Collision ? CollisionTile : EncounterTile;
        var path = PathOf(MarkersPath);
        var names = TileNames.ByName(Find(path)?.TileNames);

        return names.TryGetValue(tileName, out var id)
            ? new TileRef(path, id)
            : throw new InvalidOperationException($"Tileset '{MarkersPath}' with a tile named '{tileName}' is needed to paint this layer.");
    }

    private void CreateMissingTilesets(List<string> problems)
    {
        var usedImages = Directory.EnumerateFiles(paths.Tilesets, "*" + TiledTilesetWriter.Extension, SearchOption.AllDirectories)
            .Select(TryRead)
            .Where(t => t is not null)
            .Select(t => t!.ImagePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var image in Directory.EnumerateFiles(paths.Tilesets, "*.png", SearchOption.AllDirectories).ToList())
        {
            if (usedImages.Contains(Path.GetFullPath(image)) || File.Exists(Path.ChangeExtension(image, TiledTilesetWriter.Extension)))
                continue;

            try
            {
                TiledTilesetWriter.CreateForImage(image);
            }
            catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                problems.Add(exception.Message);
            }
        }
    }

    private void Load(string path, List<PaletteTileset> tilesets, List<string> problems)
    {
        try
        {
            var tileset = TiledMapReader.ReadTileset(path);
            if (!File.Exists(tileset.ImagePath))
                throw new FileNotFoundException($"Image '{tileset.ImagePath}' of tileset '{path}' does not exist.");

            var folder = Path.GetDirectoryName(RelativePathOf(tileset.SourcePath!))?.Replace('\\', '/') ?? string.Empty;
            tilesets.Add(new PaletteTileset(folder, tileset));
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            problems.Add(exception.Message);
        }
    }

    private static Tileset? TryRead(string path)
    {
        try
        {
            return TiledMapReader.ReadTileset(path);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
