using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Server;
using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Ui;

public class EditorCommands(EditorSession session, MapStorage storage, Action<IDialog> open, Action stampsChanged, Action refreshed)
{
    public void LogOut() => WhenSaved(storage.LogOut);

    public void New() => session.Try(() => WhenSaved(() => open(new NewMapDialog(storage.NewMap))));

    public void Open() => session.Try(() => WhenSaved(() => storage.RefreshList(() => open(new ListDialog("Open map", storage.Names, "No maps on the server yet. Create a new one.", OpenNow)))));

    public void OpenMap(string name) => session.Try(() => WhenSaved(() => OpenNow(name)));

    public void Save() => session.Try(() => storage.Save());

    public void SaveCopy() => session.Try(() => open(new NameDialog("Save map as copy", "Name of the copy", storage.SaveCopy, session.MapName + "_copy")));

    public void Rename() => session.Try(() => open(new NameDialog("Rename map", "New name", storage.Rename, session.MapName, "Rename")));

    public void Delete() => session.Try(() => open(new ChoiceDialog(
        "Delete map",
        [$"Delete '{session.MapName}' for everyone?", "You can bring it back with File, Deleted maps."],
        ("Delete", () => session.Try(storage.Delete)))));

    public void ShowDeleted() => session.Try(() => WhenSaved(() => storage.ListDeleted(maps => open(new ListDialog(
        "Bring back a deleted map",
        maps.Select(m => m.Name).ToList(),
        "There are no deleted maps.",
        name => session.Try(() => storage.Restore(maps.First(m => m.Name == name))))))));

    public void Refresh()
    {
        if (session.Try(storage.Reload))
            refreshed();
    }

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

    public void ShowConflict(SaveConflict conflict)
    {
        (string, Action) copy = ("Save as copy", SaveCopy);
        (string, Action) load = ("Load theirs", () => session.Try(storage.LoadServerVersion));

        if (conflict.CanLoadServerVersion)
            open(new ChoiceDialog("Not saved", [conflict.Message, "Save your work as a copy, or load the other version and lose yours."], copy, load));
        else
            open(new ChoiceDialog("Not saved", [conflict.Message, "Save your work as a copy to keep it."], copy));
    }

    public void ShowOlderTilesets(IReadOnlyList<OlderTileset> tilesets) =>
        open(new ListDialog(
            "Your tilesets are older than this map",
            tilesets.Select(t => $"{t.Name}: {t.TileCount} tiles here, {t.MapTileCount} when the map was saved")
                .Append("Update the map editor, or pull the latest version from Git and press F5.")
                .ToList(),
            string.Empty));

    public void WhenSaved(Action action)
    {
        session.EndStroke();
        if (session.Document is { IsDirty: true })
            open(new UnsavedDialog(session.MapName, proceed => session.Try(() => storage.Save(proceed)), () => session.Try(action)));
        else
            session.Try(action);
    }

    private void OpenNow(string name)
    {
        if (!storage.HasDraft(name))
        {
            session.Try(() => storage.OpenMap(name));
            return;
        }

        (string, Action) restore = ("Open my work", () => session.Try(() => storage.OpenDraft(name)));
        if (storage.IsOnServer(name))
        {
            open(new ChoiceDialog("Unsaved work", [$"There is unsaved work on '{name}' on this computer.", "Open it, or discard it and open the version on the server."], restore, ("Discard it", () => session.Try(() => storage.OpenServerVersion(name)))));
            return;
        }

        restore.Item2();
    }
}
