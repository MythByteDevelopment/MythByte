using System.Text.Json;
using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Content;

public class StampLibrary(ContentPaths paths, TilesetLibrary tilesets)
{
    private const string Extension = ".json";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public IReadOnlyList<Stamp> For(Tileset tileset)
    {
        var own = ReadFile(FileFor(tileset.SourcePath!));

        return own
            .Concat(Included(tileset).Where(i => own.All(o => o.Name != i.Name)))
            .Select(ToStamp)
            .OfType<Stamp>()
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public void Save(Stamp stamp)
    {
        if (string.IsNullOrWhiteSpace(stamp.Name))
            throw new ArgumentException("Give the stamp a name.");

        if (stamp.Cells.Count == 0)
            throw new ArgumentException("Select at least one tile for a stamp.");

        var file = FileFor(stamp.Cells[0].Tile.TilesetKey);
        var stamps = ReadFile(file).Where(s => s.Name != stamp.Name).Append(ToFile(stamp)).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToList();
        WriteFile(file, stamps);
    }

    public void Delete(Tileset tileset, string name)
    {
        var file = FileFor(tileset.SourcePath!);
        var stamps = ReadFile(file);
        if (stamps.All(s => s.Name != name))
            throw new InvalidOperationException($"Stamp '{name}' comes with the map editor and cannot be deleted here.");

        WriteFile(file, stamps.Where(s => s.Name != name).ToList());
    }

    private List<StampFile> Included(Tileset tileset) =>
        paths.IncludedStamps is { } folder ? ReadFile(FileFor(tileset.SourcePath!, folder)) : [];

    private string FileFor(string tilesetPath) => FileFor(tilesetPath, paths.Stamps);

    private string FileFor(string tilesetPath, string folder)
    {
        if (!Path.IsPathRooted(tilesetPath))
            throw new ArgumentException("Tiles of a tileset embedded in the map cannot be saved as a stamp.");

        return Path.Combine(folder, Path.ChangeExtension(tilesets.RelativePathOf(tilesetPath), Extension));
    }

    private Stamp? ToStamp(StampFile file)
    {
        var cells = file.Cells.Select(c => Resolve(c) is { } tile ? new StampCell(c.X, c.Y, tile) : null).ToList();
        return cells.Contains(null) ? null : new Stamp(file.Name, file.Width, file.Height, cells.OfType<StampCell>().ToList());
    }

    private TileRef? Resolve(StampFileCell cell)
    {
        var path = tilesets.PathOf(cell.Tileset);
        if (tilesets.Find(path) is not { } tileset)
            return null;

        if (cell.Name is null || tileset.TileNames?.GetValueOrDefault(cell.Id) == cell.Name)
            return cell.Id < tileset.TileCount ? new TileRef(path, cell.Id) : null;

        return TileNames.ByName(tileset.TileNames).TryGetValue(cell.Name, out var id) ? new TileRef(path, id) : null;
    }

    private StampFile ToFile(Stamp stamp) =>
        new(stamp.Name, stamp.Width, stamp.Height, stamp.Cells.Select(c => new StampFileCell(
            c.X,
            c.Y,
            Path.IsPathRooted(c.Tile.TilesetKey) ? tilesets.RelativePathOf(c.Tile.TilesetKey) : throw new ArgumentException("Tiles of a tileset embedded in the map cannot be saved as a stamp."),
            c.Tile.TileId,
            tilesets.Find(c.Tile.TilesetKey)?.TileNames?.GetValueOrDefault(c.Tile.TileId))).ToList());

    private static List<StampFile> ReadFile(string path)
    {
        if (!File.Exists(path))
            return [];

        try
        {
            return JsonSerializer.Deserialize<List<StampFile>>(File.ReadAllText(path), JsonOptions) ?? [];
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Stamp file '{path}' is not valid: {exception.Message}", exception);
        }
    }

    private static void WriteFile(string path, List<StampFile> stamps)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(stamps, JsonOptions) + "\n");
    }
}
