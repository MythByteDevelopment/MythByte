using MythByte.Shared.Maps;
using MythByte.Shared.Security;
using MythByte.Shared.World;

namespace MythByte.MapTool;

public class ImportMapsCommand(ServerLogin login) : IMapToolCommand
{
    public string Name => "import-maps";
    public string Usage => $"{Name} {ServerLogin.UrlUsage} <Content/Maps folder>";

    public async Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output)
    {
        var (url, rest) = ServerLogin.ReadUrl(arguments);
        if (rest.Count != 1)
            throw new UsageException();

        var folder = Path.GetFullPath(rest[0]);
        var files = Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*" + ServerMapFormat.Extension, SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToList()
            : [];
        if (files.Count == 0)
        {
            output.WriteLine($"No {ServerMapFormat.Extension} maps found in '{folder}'.");
            return 1;
        }

        if (await login.LogInAsync(url, Permissions.Developer, output) is not { } api)
            return 1;

        var known = await api.ListAsync(WorldDocumentType.Map);
        var deleted = await api.ListAsync(WorldDocumentType.Map, true);
        if (!known.Succeeded || !deleted.Succeeded)
        {
            output.WriteLine(login.TextOf(known.Succeeded ? deleted : known));
            return 1;
        }

        var names = known.Value!.Concat(deleted.Value!).Select(m => m.Name).ToHashSet(StringComparer.Ordinal);
        var failed = false;
        foreach (var file in files)
        {
            var name = Path.ChangeExtension(Path.GetRelativePath(folder, file), null).Replace('\\', '/');
            if (names.Contains(name))
            {
                output.WriteLine($"{name}: already on the server, skipped.");
                continue;
            }

            try
            {
                var map = TiledMapReader.ReadForEditing(file).Map;
                var response = await api.CreateAsync(WorldDocumentType.Map, new CreateWorldDocumentRequest { Name = name, Content = ServerMapFormat.Write(map, folder) });
                output.WriteLine($"{name}: {(response.Succeeded ? "imported." : login.TextOf(response))}");
                failed |= !response.Succeeded;
            }
            catch (Exception exception) when (exception is InvalidDataException or IOException or ArgumentException)
            {
                output.WriteLine($"{name}: {exception.Message}");
                failed = true;
            }
        }

        return failed ? 1 : 0;
    }
}
