using System.Globalization;
using Microsoft.Extensions.Options;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Live;
using MythByte.MapEditor.Options;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;
using MythByte.Shared.Maps;
using MythByte.Shared.World.Backups;

namespace MythByte.MapEditor.Server;

public class BackupStorage(
    EditorSession session,
    IDeveloperApi api,
    MapStorage maps,
    LiveSession live,
    TilesetLibrary tilesets,
    ContentPaths paths,
    IOptions<MapEditorOptions> options,
    LanguageCatalog texts)
{
    public static string DateOf(WorldBackupSummary backup) => backup.CreatedAt.ToLocalTime().ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture);

    public void List(Action<IReadOnlyList<WorldBackupSummary>> show) =>
        maps.Run("Loading the backups", api.ListBackupsAsync, response =>
        {
            if (maps.Check(response))
                show(response.Value!);
        });

    public void Open(WorldBackupSummary backup, Action<WorldBackupResponse> show) =>
        maps.Run("Opening the backup", () => api.GetBackupAsync(backup.Id), response =>
        {
            if (maps.Check(response))
                show(response.Value!);
        });

    public void Make(string name)
    {
        if (WorldBackupRules.NameProblem(name) is { } problem)
            throw new ArgumentException(texts.InEnglish(problem));

        maps.Run("Making a backup", () => api.CreateBackupAsync(new CreateWorldBackupRequest { Name = name }), response =>
        {
            if (maps.Check(response))
                session.Report($"Backup '{response.Value!.Name}' made.");
        });
    }

    public void View(WorldBackupSummary backup, WorldBackupDocumentSummary map) =>
        maps.Run($"Opening '{map.Name}' from the backup", () => api.GetBackupDocumentAsync(backup.Id, map.Id), response =>
        {
            if (!maps.Check(response))
                return;

            var stored = response.Value!;
            var document = MapDocument.Open(stored.Id, stored.Name, ServerMapFormat.Read(stored.Content, stored.Name, paths.Maps), tilesets, options.Value.UndoSteps);
            live.Leave();
            session.Show(document, DateOf(backup));
            session.Report($"Looking at '{stored.Name}' in the backup of {DateOf(backup)}. Nothing here can be changed.");
        });

    public void RestoreEverything(WorldBackupSummary backup) =>
        maps.Run("Restoring everything", () => api.RestoreBackupAsync(backup.Id), response =>
        {
            if (!maps.Check(response))
                return;

            session.Report($"Restored everything from the backup of {DateOf(backup)}.");
            maps.RefreshList();
        });

    public void RestoreOne(WorldBackupSummary backup, WorldBackupDocumentSummary document) =>
        maps.Run($"Restoring '{document.Name}'", () => api.RestoreBackupDocumentAsync(backup.Id, document.Id), response =>
        {
            if (!maps.Check(response))
                return;

            var name = response.Value!.Name;
            session.Report($"Restored '{name}' from the backup of {DateOf(backup)}.");
            maps.RefreshList(() =>
            {
                if (session.IsReadOnly && session.Document?.Id == document.Id)
                    maps.OpenMap(name);
            });
        });

    public void Delete(WorldBackupSummary backup) =>
        maps.Run("Deleting the backup", () => api.DeleteBackupAsync(backup.Id), response =>
        {
            if (maps.Check(response))
                session.Report($"Deleted the backup of {DateOf(backup)}.");
        });

    public void Download(WorldBackupSummary backup) =>
        maps.Run("Downloading the backup", () => api.DownloadBackupAsync(backup.Id), response =>
        {
            if (!maps.Check(response))
                return;

            var directory = options.Value.DownloadsDirectory.Length > 0 ? options.Value.DownloadsDirectory : EditorFolders.Downloads;
            var path = Path.GetFullPath(Path.Combine(directory, $"mythbyte-maps-{backup.CreatedAt.ToLocalTime().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.zip"));
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(path, response.Value!);
            session.Report($"Backup saved as {path}");
        });
}
