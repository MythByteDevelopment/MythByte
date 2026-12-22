using MythByte.MapEditor.Content;
using MythByte.MapEditor.Editing;

namespace MythByte.MapEditor.Ui;

public class EditorCommands(EditorSession session, MapLibrary maps, Action<IDialog> open, Action filesChanged, Action refreshed)
{
    public void New() => WhenSaved(() => open(new NewMapDialog(session.NewMap)));

    public void Open() => WhenSaved(() => open(new ListDialog("Open map", maps.List(), "No maps in Content/Maps yet. Create a new one.", name => session.Try(() => session.OpenMap(name)))));

    public void OpenMap(string name) => WhenSaved(() => session.Try(() => session.OpenMap(name)));

    public bool Save()
    {
        var saved = session.Try(session.Save);
        filesChanged();
        return saved;
    }

    public void Refresh()
    {
        if (session.Try(session.Refresh))
            refreshed();
    }

    public void EditObject() => open(new ObjectDialog(session, open));

    public void SaveStamp() =>
        open(new NameDialog("Save stamp", "Stamp name", name =>
        {
            session.SaveStamp(name);
            filesChanged();
        }));

    public void ShowMissing() =>
        open(new ListDialog(
            "Tiles whose name no longer exists",
            session.Document!.MissingTiles.Select(m => $"{m.TileName} ({m.Tileset}) - {m.Layer} at {m.X}, {m.Y}").ToList(),
            "No missing tiles."));

    public void WhenSaved(Action action)
    {
        session.EndStroke();
        if (session.Document is { IsDirty: true })
            open(new UnsavedDialog(session.MapName, Save, action));
        else
            action();
    }
}
