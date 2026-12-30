using Microsoft.Xna.Framework;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Notes;
using MythByte.MapEditor.Server;
using MythByte.Shared.Maps;
using MythByte.Shared.World.Notes;

namespace MythByte.MapEditor.Ui;

public class EditorCommands(EditorSession session, MapStorage storage, NoteBoard notes, Action<IDialog> open, Action stampsChanged, Action refreshed)
{
    private const string Nobody = "(nobody)";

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

    public void PlaceNote(Rectangle area) => PlaceNote(area, string.Empty);

    public void EditNote()
    {
        if (notes.Selected is { } note)
            EditNote(note.Id, note.Text);
    }

    public void AssignNote()
    {
        if (notes.Selected is not { } note)
            return;

        session.Try(() => notes.ListTeam(team => open(new ListDialog(
            "Assign to",
            [Nobody, .. team.Select(t => t.Username)],
            string.Empty,
            name => session.Try(() => notes.Assign(note.Id, team.FirstOrDefault(t => t.Username == name)))))));
    }

    public void DeleteNote()
    {
        if (notes.Selected is not { } note)
            return;

        open(new ChoiceDialog(
            "Delete note",
            [$"Delete the note of {note.Author} and its replies for everyone?", "This cannot be undone. Resolve it to keep it."],
            ("Delete", () => session.Try(() => notes.Delete(note.Id)))));
    }

    public void ShowAllNotes() => session.Try(() => notes.ListAll(all => open(new NotesDialog(all, storage.Account?.Id, ShowNote))));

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

    public void WhenSent(Action action) => session.Try(() => storage.WhenSent(() => session.Try(action), () => open(new ChoiceDialog(
        "No connection",
        [$"{Changes(session.Document!.Edits.PendingCount)} in '{session.MapName}' could not be sent yet.", "They are kept on this computer. You can send them when you open the map again."],
        ("Continue", () => session.Try(() =>
        {
            storage.KeepPending();
            action();
        }))))));

    private void PlaceNote(Rectangle area, string text) =>
        open(new NoteDialog("New note", "Place", written => session.Try(() => notes.Place(area, written, () => PlaceNote(area, written))), text));

    private void EditNote(Guid id, string text) =>
        open(new NoteDialog("Edit note", "Save", written => session.Try(() => notes.Edit(id, written, () => EditNote(id, written))), text));

    private void ShowNote(MapNoteResponse note)
    {
        if (session.Document?.Id == note.MapId)
            notes.Focus(note.Id);
        else
            WhenSent(() => storage.OpenMap(note.MapId, note.MapName, () => notes.Focus(note.Id)));
    }

    private static string Changes(int count) => count == 1 ? "1 change" : $"{count} changes";
}
