using System.Text.Json;
using Microsoft.Extensions.Options;
using MythByte.MapEditor.Options;

namespace MythByte.MapEditor.Server;

public class DraftStore
{
    private const string Extension = ".json";
    private const char FolderSeparator = '.';

    private readonly string _directory;

    public DraftStore(IOptions<MapEditorOptions> options)
    {
        var root = options.Value.DraftsDirectory.Length > 0
            ? options.Value.DraftsDirectory
            : EditorFolders.Drafts;
        var server = new Uri(options.Value.ApiBaseUrl);
        _directory = Path.GetFullPath(Path.Combine(root, $"{server.Host}_{server.Port}"));
    }

    public IReadOnlyList<string> Names() =>
        Directory.Exists(_directory)
            ? Directory.EnumerateFiles(_directory, "*" + Extension).Select(f => Path.GetFileNameWithoutExtension(f).Replace(FolderSeparator, '/')).ToList()
            : [];

    public bool Has(string name) => File.Exists(PathOf(name));

    public MapDraft Read(string name)
    {
        try
        {
            return JsonSerializer.Deserialize<MapDraft>(File.ReadAllText(PathOf(name))) ?? throw new InvalidDataException($"The kept copy of '{name}' is empty.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"The kept copy of '{name}' is not valid: {exception.Message}", exception);
        }
    }

    public void Keep(MapDraft draft)
    {
        Directory.CreateDirectory(_directory);
        var path = PathOf(draft.Name);
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(draft));
        File.Move(temporaryPath, path, true);
    }

    public void Delete(string name)
    {
        if (Has(name))
            File.Delete(PathOf(name));
    }

    private string PathOf(string name) => Path.Combine(_directory, name.Replace('/', FolderSeparator) + Extension);
}
