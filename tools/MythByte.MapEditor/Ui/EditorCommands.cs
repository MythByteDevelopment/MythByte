using MythByte.MapEditor.Editing;
using MythByte.MapEditor.History;
using MythByte.MapEditor.Server;
using MythByte.Shared.Maps;
using MythByte.Shared.World.History;

namespace MythByte.MapEditor.Ui;

public class EditorCommands(EditorSession session, MapStorage storage, MapHistory history, Action<IDialog> open, Action stampsChanged, Action refreshed)
{
    private const string Everyone = "Everyone";
    private const string AllLayers = "All layers";

    public void LogOut() => WhenSent(storage.LogOut);

    public void New() => session.Try(() => WhenSent(() => open(new NewMapDialog(storage.NewMap))));

    public void Open() => session.Try(() => WhenSent(() => storage.RefreshList(() => open(new ListDialog("Open map", storage.Names, "No maps on the server yet. Create a new one.", storage.OpenMap)))));

    public void OpenMap(string name) => session.Try(() => WhenSent(() => storage.OpenMap(name)));

    public void SaveCopy() => session.Try(() => WhenSent(() => open(new NameDialog("Save map as copy", "Name of the copy", storage.SaveCopy, session.MapName + "_copy"))));

    public void Rename() => session.Try(() => open(new NameDialog("Rename map", "New name", storage.Rename, session.MapName, "Rename")));

    public void Delete() => session.Try(() => open(new ChoiceDialog(
        "Delete map",
        [$"Delete '{session.MapName}' for everyone?", "You can bring it back with File, Deleted maps."],
        ("Delete", () => session.Try(storage.Delete)))));

    public void ShowDeleted() => session.Try(() => WhenSent(() => storage.ListDeleted(maps => open(new ListDialog(
        "Bring back a deleted map",
        maps.Select(m => m.Name).ToList(),
        "There are no deleted maps.",
        name => session.Try(() => storage.Restore(maps.First(m => m.Name == name))))))));

    public void Refresh() => WhenSent(() =>
    {
        if (session.Try(storage.Reload))
            refreshed();
    });

    public void EditObject() => open(new ObjectDialog(session, open));

    public void SaveStamp() =>
        open(new NameDialog("Save stamp", "Stamp name", name =>
        {
            session.SaveStamp(name);
            stampsChanged();
        }));

    public void ShowMissing() =>
        open(new ListDialog(
            "Tiles whose name no longer exists",
            session.Document!.MissingTiles.Select(m => $"{m.TileName} ({m.Tileset}) - {m.Layer} at {m.X}, {m.Y}").ToList(),
            "No missing tiles."));

    public void ShowDraft(MapDraft draft) =>
        open(new ChoiceDialog(
            "Changes that were never sent",
            [$"On {draft.SavedAt.ToLocalTime():d MMM HH:mm} the connection was gone while you had {Changes(draft.Count)} in '{draft.Name}'.", "Send them now, or discard them. Sending replaces what others made in the same places."],
            ("Send them", () => session.Try(() => storage.SendDraft(draft))),
            ("Discard them", () => session.Try(() => storage.DiscardDraft(draft)))));

    public void ShowOlderTilesets(IReadOnlyList<OlderTileset> tilesets) =>
        open(new ListDialog(
            "Your tilesets are older than this map",
            tilesets.Select(t => $"{t.Name}: {t.TileCount} tiles here, {t.MapTileCount} when the map was saved")
                .Append("Update the map editor, or pull the latest version from Git and press F5.")
                .ToList(),
            string.Empty));

    public void PreviewRevert(Action preview) => WhenSent(preview);

    public void ShowDeletedObjects() => WhenSent(() => history.ListDeletedObjects(deleted => open(new ListDialog(
        "Bring back a deleted object",
        deleted.Select(HistoryText.Of).ToList(),
        "There are no deleted objects on this map.",
        row => PreviewRevert(() => history.PreviewObject(deleted.First(d => HistoryText.Of(d) == row)))))));

    public void ChooseHistoryPerson() => open(new ListDialog(
        "Changes made by",
        [Everyone, .. history.People.Select(p => p.Name)],
        string.Empty,
        name => history.FilterPerson(history.People.FirstOrDefault(p => p.Name == name))));

    public void ChooseHistoryLayer() => open(new ListDialog(
        "Changes on",
        [AllLayers, .. EditorSession.PaintLayers, MapLayers.Objects, WorldHistorySelection.SettingsLayer],
        string.Empty,
        layer => history.FilterLayer(layer == AllLayers ? null : layer)));

    public void WhenSent(Action action) => session.Try(() => storage.WhenSent(() => session.Try(action), () => open(new ChoiceDialog(
        "No connection",
        [$"{Changes(session.Document!.Edits.PendingCount)} in '{session.MapName}' could not be sent yet.", "They are kept on this computer. You can send them when you open the map again."],
        ("Continue", () => session.Try(() =>
        {
            storage.KeepPending();
            action();
        }))))));

    private static string Changes(int count) => count == 1 ? "1 change" : $"{count} changes";
}
