using System.Text.Json;
using Microsoft.Extensions.Options;
using MythByte.MapEditor.Options;

namespace MythByte.MapEditor.Server;

public class DraftStore
{
    private const string Extension = ".json";
    private const char Separator = '_';

    private readonly string _directory;

    public DraftStore(IOptions<MapEditorOptions> options)
    {
        var root = options.Value.DraftsDirectory.Length > 0
            ? options.Value.DraftsDirectory
            : EditorFolders.Drafts;
        var server = new Uri(options.Value.ApiBaseUrl);
        _directory = Path.GetFullPath(Path.Combine(root, $"{server.Host}_{server.Port}"));
    }

    public bool Has(Guid mapId) => PathsOf(mapId).Count > 0;

    public MapDraft? Read(Guid mapId)
    {
        if (PathsOf(mapId).FirstOrDefault() is not { } path)
            return null;

        try
        {
            return JsonSerializer.Deserialize<MapDraft>(File.ReadAllText(path)) ?? throw new InvalidDataException($"The kept edits in '{path}' are empty.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"The kept edits in '{path}' are not valid: {exception.Message}", exception);
        }
    }

    public void Keep(MapDraft draft)
    {
        Directory.CreateDirectory(_directory);
        var path = PathOf(draft.MapId, draft.EditorId);
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(draft));
        File.Move(temporaryPath, path, true);
    }

    public void Delete(Guid mapId, Guid editorId) => File.Delete(PathOf(mapId, editorId));

    private List<string> PathsOf(Guid mapId) =>
        Directory.Exists(_directory)
            ? Directory.EnumerateFiles(_directory, $"{mapId:N}{Separator}*{Extension}").OrderBy(File.GetLastWriteTimeUtc).ToList()
            : [];

    private string PathOf(Guid mapId, Guid editorId) => Path.Combine(_directory, $"{mapId:N}{Separator}{editorId:N}{Extension}");
}
