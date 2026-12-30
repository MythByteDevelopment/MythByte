using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Server;
using MythByte.Shared.World;
using MythByte.Shared.World.Backups;

namespace MythByte.MapEditor.Ui;

public class BackupCommands(EditorSession session, BackupStorage backups, Action<IDialog> open)
{
    private const string KeptText = "How it is now is kept as a backup first.";

    public void Show() => session.Try(() => backups.List(list => open(new RowsDialog(
        "Backups",
        list.Select(TextOf).ToList(),
        "There are no backups yet.",
        index => ShowBackup(list[index]),
        ("Make a backup", () => open(new NameDialog("Make a backup", "Name of the backup", backups.Make)))))));

    private void ShowBackup(WorldBackupSummary backup) => session.Try(() => backups.Open(backup, opened => open(new RowsDialog(
        $"Backup of {BackupStorage.DateOf(opened)}",
        opened.Documents.Select(TextOf).ToList(),
        "This backup is empty.",
        index => ShowDocument(opened, opened.Documents[index]),
        ("Restore everything", () => Confirm(
            "Restore everything",
            [$"Put everything back to {BackupStorage.DateOf(opened)}, for everyone?", "Maps made after that move to File, Deleted maps.", KeptText],
            "Restore everything",
            () => backups.RestoreEverything(opened))),
        ("Download", () => session.Try(() => backups.Download(opened))),
        ("Delete", () => Confirm(
            "Delete backup",
            [$"Delete the backup of {BackupStorage.DateOf(opened)}?", "This cannot be undone. The maps themselves stay."],
            "Delete",
            () => backups.Delete(opened)))))));

    private void ShowDocument(WorldBackupSummary backup, WorldBackupDocumentSummary document)
    {
        (string, Action) restore = ("Restore", () => Confirm(
            $"Restore {TextOf(document)}",
            [$"Put '{document.Name}' back to {BackupStorage.DateOf(backup)}, for everyone?", KeptText],
            "Restore",
            () => backups.RestoreOne(backup, document)));
        (string, Action)[] choices = document.Type == WorldDocumentType.Map
            ? [("Look at it", () => session.Try(() => backups.View(backup, document))), restore]
            : [restore];

        open(new ChoiceDialog(TextOf(document), [$"From the backup of {BackupStorage.DateOf(backup)}."], choices));
    }

    private void Confirm(string title, IReadOnlyList<string> lines, string text, Action run) =>
        open(new ChoiceDialog(title, lines, (text, () => session.Try(run))));

    private static string TextOf(WorldBackupSummary backup)
    {
        var reason = backup.Reason switch
        {
            WorldBackupType.Daily => "Daily",
            WorldBackupType.Named => backup.Name,
            WorldBackupType.BeforeRestore => "Before a restore",
            _ => throw new ArgumentOutOfRangeException(nameof(backup), backup.Reason, null)
        };

        return $"{BackupStorage.DateOf(backup)}   {reason}" + (backup.CreatedBy is { } name ? $"   ({name})" : string.Empty);
    }

    private static string TextOf(WorldBackupDocumentSummary document) =>
        document.Type == WorldDocumentType.Map ? document.Name : $"{document.Name} ({document.Type.ToString().ToLowerInvariant()})";
}
