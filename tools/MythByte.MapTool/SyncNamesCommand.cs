using MythByte.Shared.Maps;

namespace MythByte.MapTool;

public class SyncNamesCommand : IMapToolCommand
{
    public const string RewriteIdsOption = "--rewrite-ids";

    private const string MapPattern = "*.tmj";

    public string Name => "sync-names";
    public string Usage => $"{Name} [{RewriteIdsOption}] <map.tmj or folder>...";

    public Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output) => Task.FromResult(Run(arguments, output));

    private static int Run(IReadOnlyList<string> arguments, TextWriter output)
    {
        var rewriteIds = arguments.Contains(RewriteIdsOption);
        var paths = arguments.Where(a => a != RewriteIdsOption).ToList();
        if (paths.Count == 0)
            throw new UsageException();

        var maps = paths.SelectMany(MapsIn).Distinct().ToList();
        if (maps.Count == 0)
        {
            output.WriteLine("No .tmj maps found.");
            return 1;
        }

        var failed = false;
        foreach (var map in maps)
        {
            try
            {
                var result = TileNameSync.Sync(map, rewriteIds);
                output.WriteLine(Describe(result, rewriteIds));
                failed |= result.IdsOutdated && !rewriteIds;
            }
            catch (Exception exception) when (exception is InvalidDataException or FileNotFoundException or ArgumentException)
            {
                output.WriteLine($"{map}: {exception.Message}");
                failed = true;
            }
        }

        return failed ? 1 : 0;
    }

    private static IEnumerable<string> MapsIn(string path)
    {
        if (Directory.Exists(path))
            return Directory.EnumerateFiles(path, MapPattern, SearchOption.AllDirectories).Select(Path.GetFullPath);

        return [Path.GetFullPath(path)];
    }

    private static string Describe(TileNameSyncResult result, bool rewriteIds) => result switch
    {
        { IdsOutdated: true } when !rewriteIds => $"{result.Path}: tile ids do not match the current tilesets; run again with {RewriteIdsOption} to rewrite them.",
        { IdsOutdated: true } => $"{result.Path}: tile ids rewritten to the current tileset order and tile names updated.",
        { Changed: true } => $"{result.Path}: tile names updated.",
        _ => $"{result.Path}: up to date."
    };
}
