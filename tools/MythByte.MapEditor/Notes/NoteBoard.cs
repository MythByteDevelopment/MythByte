using Microsoft.Xna.Framework;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Live;
using MythByte.MapEditor.Server;
using MythByte.Shared.Api;
using MythByte.Shared.Responses;
using MythByte.Shared.World.Notes;

namespace MythByte.MapEditor.Notes;

public class NoteBoard
{
    private readonly EditorSession _session;
    private readonly MapStorage _storage;
    private readonly IDeveloperApi _api;
    private readonly Dictionary<Guid, MapNoteResponse> _notes = [];
    private readonly HashSet<Guid> _deleted = [];

    public NoteBoard(EditorSession session, MapStorage storage, LiveSession live, IDeveloperApi api)
    {
        _session = session;
        _storage = storage;
        _api = api;
        live.NotesLoaded += Load;
        live.NoteChanged += Show;
        live.NoteDeleted += Remove;
    }

    public event Action<Rectangle>? FocusRequested;

    public bool ShowNotes { get; set; } = true;
    public bool ShowResolved { get; set; }
    public Guid? SelectedId { get; set; }

    public MapNoteResponse? Selected => SelectedId is { } id ? _notes.GetValueOrDefault(id) : null;

    public IEnumerable<MapNoteResponse> Listed => _notes.Values
        .Where(n => ShowResolved || n.ResolvedAt is null || n.Id == SelectedId)
        .OrderByDescending(n => n.CreatedAt)
        .ThenBy(n => n.Id);

    public IEnumerable<MapNoteResponse> OnMap => ShowNotes ? Listed.Reverse() : [];

    public MapNoteResponse? At(Point cell) =>
        OnMap.Where(n => n.X == cell.X && n.Y == cell.Y).OrderBy(n => n.Id == SelectedId ? 1 : 0).LastOrDefault();

    public static Rectangle AreaOf(MapNoteResponse note) => new(note.X, note.Y, note.Width, note.Height);

    public void Open()
    {
        _session.Tool = EditorTool.Notes;
        ShowNotes = true;
    }

    public void Place(Rectangle area, string text, Action failed)
    {
        if (_session.Document is not { } document)
            return;

        Send("Placing the note", () => _api.CreateNoteAsync(new CreateMapNoteRequest { MapId = document.Id, Area = ToArea(area), Text = text }), note =>
        {
            SelectedId = note.Id;
            ShowNotes = true;
            _session.Report("Note placed. Only the team can see it.");
        }, failed);
    }

    public void Edit(Guid id, string text, Action failed) =>
        Send("Changing the note", () => _api.EditNoteAsync(id, new MapNoteTextRequest { Text = text }), _ => _session.Report("Note changed."), failed);

    public void Reply(Guid id, string text, Action done) =>
        Send("Placing the reply", () => _api.ReplyToNoteAsync(id, new MapNoteTextRequest { Text = text }), _ =>
        {
            done();
            _session.Report("Reply placed.");
        });

    public void MoveSelected(int cellsX, int cellsY)
    {
        if (_session.Document is not { } document || Selected is not { } note || (cellsX == 0 && cellsY == 0))
            return;

        var area = AreaOf(note);
        area.X = Math.Clamp(area.X + cellsX, 0, Math.Max(0, document.Map.Width - area.Width));
        area.Y = Math.Clamp(area.Y + cellsY, 0, Math.Max(0, document.Map.Height - area.Height));
        if (area == AreaOf(note))
            return;

        Send("Moving the note", () => _api.MoveNoteAsync(note.Id, ToArea(area)), _ => _session.Report($"Moved the note to ({area.X}, {area.Y})."));
    }

    public void Assign(Guid id, MapNoteTeammate? teammate) =>
        Send("Assigning the note", () => _api.AssignNoteAsync(id, new AssignMapNoteRequest { AccountId = teammate?.Id }), _ =>
            _session.Report(teammate is null ? "The note is not assigned to anyone." : $"Assigned the note to {teammate.Username}."));

    public void Resolve(Guid id, bool resolved) =>
        Send(resolved ? "Resolving the note" : "Opening the note again", () => _api.ResolveNoteAsync(id, new ResolveMapNoteRequest { Resolved = resolved }), _ =>
            _session.Report(resolved ? "Note resolved." : "Note opened again."));

    public void Delete(Guid id) =>
        _storage.Send("Deleting the note", () => _api.DeleteNoteAsync(id), _ =>
        {
            Remove(id);
            _session.Report("Note deleted.");
        });

    public void ListTeam(Action<IReadOnlyList<MapNoteTeammate>> show) =>
        _storage.Send("Loading the team", _api.ListTeamAsync, show);

    public void ListAll(Action<IReadOnlyList<MapNoteResponse>> show) =>
        _storage.Send("Loading the notes", _api.ListNotesAsync, show);

    public void Focus(Guid id)
    {
        if (_notes.GetValueOrDefault(id) is not { } note)
        {
            _session.Report("This note no longer exists. Someone may have deleted it.", true);
            return;
        }

        Open();
        SelectedId = id;
        FocusRequested?.Invoke(AreaOf(note));
    }

    private void Send(string label, Func<Task<ApiResponse<MapNoteResponse>>> call, Action<MapNoteResponse> done, Action? failed = null) =>
        _storage.Send(label, call, note =>
        {
            Show(note);
            done(note);
        }, failed);

    private void Load(IReadOnlyList<MapNoteResponse> notes)
    {
        _notes.Clear();
        _deleted.Clear();
        foreach (var note in notes)
            _notes[note.Id] = note;
        if (Selected is null)
            SelectedId = null;
    }

    private void Show(MapNoteResponse note)
    {
        if (_session.Document?.Id != note.MapId || _deleted.Contains(note.Id) || _notes.GetValueOrDefault(note.Id)?.Version >= note.Version)
            return;

        _notes[note.Id] = note;
    }

    private void Remove(Guid id)
    {
        _deleted.Add(id);
        _notes.Remove(id);
        if (SelectedId == id)
            SelectedId = null;
    }

    private static MapNoteArea ToArea(Rectangle area) => new() { X = area.X, Y = area.Y, Width = area.Width, Height = area.Height };
}
