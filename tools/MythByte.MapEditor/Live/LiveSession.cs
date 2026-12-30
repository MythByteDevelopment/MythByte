using System.Diagnostics;
using Microsoft.Extensions.Options;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Options;
using MythByte.Shared.Maps;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;
using MythByte.Shared.World.Notes;

namespace MythByte.MapEditor.Live;

public class LiveSession(ILiveConnection connection, LiveBatchFormat format, ContentPaths paths, TilesetLibrary tilesets, IOptions<MapEditorOptions> options)
{
    private const float SendInterval = 0.1f;
    private const float RetryAfterError = 5f;
    private const int EventMilliseconds = 8;

    private static readonly float[] RetryDelays = [0, 1, 2, 5, 10];

    private readonly Dictionary<Guid, LivePerson> _people = [];
    private MapDocument? _document;
    private Guid _editorId;
    private Guid _openingEditorId;
    private Guid _sessionId;
    private Task<ApiResponse<LiveJoined>>? _joining;
    private Task<ApiResponse<bool>>? _sending;
    private int _sequence;
    private int _batchNumber;
    private bool _isUnaccepted;
    private int _attempts;
    private float _retryIn;
    private float _sinceSent;
    private float _sinceCursor;
    private LiveCursor _cursor = LiveCursor.None;
    private LiveCursor _sentCursor = LiveCursor.None;

    public event Action? ConnectionLost;
    public event Action? ConnectionRestored;
    public event Action<ApiResponse<LiveJoined>>? LoginRefused;
    public event Action<string>? Refused;
    public event Action<string, string>? Renamed;
    public event Action<string?>? Deleted;
    public event Action<string>? Unusable;
    public event Action<IReadOnlyList<MapNoteResponse>>? NotesLoaded;
    public event Action<MapNoteResponse>? NoteChanged;
    public event Action<Guid>? NoteDeleted;

    public LiveState State { get; private set; }
    public bool IsLive => State == LiveState.Live;
    public Guid EditorId => _editorId;
    public IEnumerable<LivePerson> People => _people.Values.OrderBy(p => p.EditorId == _editorId ? 0 : 1).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase);
    public IEnumerable<LivePerson> Others => _people.Values.Where(p => p.EditorId != _editorId);

    public Task<ApiResponse<LiveJoined>> OpenAsync(Guid documentId)
    {
        State = LiveState.Opening;
        _openingEditorId = Guid.NewGuid();
        return connection.JoinAsync(new LiveJoinRequest(WorldDocumentType.Map, documentId, _openingEditorId));
    }

    public MapDocument Show(LiveJoined joined)
    {
        var document = Read(joined);
        _document = document;
        _editorId = _openingEditorId;
        _batchNumber = 0;
        _isUnaccepted = false;
        _sending = null;
        _joining = null;
        _cursor = LiveCursor.None;
        Joined(joined);
        return document;
    }

    public void CancelOpening()
    {
        State = _document is null ? LiveState.Closed : LiveState.Waiting;
        _retryIn = 0;
    }

    public void Resume()
    {
        if (_document is null)
            return;

        State = LiveState.Waiting;
        _attempts = 0;
        _retryIn = 0;
    }

    public void Close()
    {
        State = LiveState.Closed;
        _document = null;
        _joining = null;
        _sending = null;
        _people.Clear();
        NotesLoaded?.Invoke([]);
    }

    public Task LogOutAsync()
    {
        Close();
        return connection.StopAsync();
    }

    public void ShowCursor(LiveCursor cursor) => _cursor = cursor;

    public void Update(float elapsedSeconds)
    {
        _sinceSent += elapsedSeconds;
        _sinceCursor += elapsedSeconds;
        if (State is not (LiveState.Opening or LiveState.Joining))
            ReadEvents();

        switch (State)
        {
            case LiveState.Live:
                CheckSending();
                Send();
                SendCursor();
                break;
            case LiveState.Joining when _joining is { IsCompleted: true } joining:
                _joining = null;
                FinishJoining(joining.GetAwaiter().GetResult());
                break;
            case LiveState.Waiting:
                _retryIn -= elapsedSeconds;
                if (_retryIn <= 0)
                    Join();
                break;
        }
    }

    private void ReadEvents()
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < EventMilliseconds && connection.TryRead(out var next))
        {
            if (next is LiveEvent.Disconnected)
            {
                if (State == LiveState.Live)
                    LoseConnection();
            }
            else if (State == LiveState.Live && next.DocumentId == _document!.Id)
            {
                Handle(next);
            }
        }
    }

    private void Handle(LiveEvent next)
    {
        switch (next)
        {
            case LiveEvent.Edited edited when Follows(edited.Sequence):
                Apply(edited);
                break;
            case LiveEvent.Accepted accepted when accepted.Number == _batchNumber && _isUnaccepted && (accepted.Sequence <= _sequence || Follows(accepted.Sequence)):
                _sequence = Math.Max(_sequence, accepted.Sequence);
                _isUnaccepted = false;
                _document!.Edits.Accept(accepted.Sequence);
                break;
            case LiveEvent.Saved saved:
                _document!.Edits.Saved(saved.Sequence);
                break;
            case LiveEvent.PeopleChanged changed:
                ShowPeople(changed.People);
                break;
            case LiveEvent.CursorMoved moved when _people.TryGetValue(moved.EditorId, out var person):
                _people[moved.EditorId] = person with { Cursor = moved.Cursor };
                break;
            case LiveEvent.Renamed renamed:
                Renamed?.Invoke(renamed.Name, renamed.By);
                break;
            case LiveEvent.Deleted deleted:
                Deleted?.Invoke(deleted.By);
                break;
            case LiveEvent.NoteChanged changed:
                NoteChanged?.Invoke(changed.Note);
                break;
            case LiveEvent.NoteDeleted deleted:
                NoteDeleted?.Invoke(deleted.NoteId);
                break;
        }
    }

    private bool Follows(int sequence)
    {
        if (sequence <= _sequence)
            return false;

        if (sequence == _sequence + 1)
            return true;

        Rejoin(0);
        return false;
    }

    private void Apply(LiveEvent.Edited edited)
    {
        try
        {
            foreach (var (key, value) in format.Read(_document!, edited.Batch))
                _document!.Edits.ApplyRemote(key, value, edited.Sequence);
            _sequence = edited.Sequence;
        }
        catch (Exception exception) when (exception is InvalidDataException or InvalidOperationException)
        {
            Unusable?.Invoke(exception.Message);
        }
    }

    private void CheckSending()
    {
        if (_sending is not { IsCompleted: true } sending)
            return;

        _sending = null;
        var response = sending.GetAwaiter().GetResult();
        if (response.Succeeded)
            return;

        if (response.MessageKey == ApiMessages.ServerUnreachable.Key)
        {
            LoseConnection();
            return;
        }

        if (response.MessageKey == WorldDocumentMessages.EditInvalid.Key)
        {
            _isUnaccepted = false;
            _document!.Edits.DropSending(_sequence);
            Refused?.Invoke(response.Message ?? response.MessageKey);
            Rejoin(0);
            return;
        }

        Rejoin(response.MessageKey == WorldDocumentMessages.NotFound.Key ? 0 : RetryAfterError);
    }

    private void Send()
    {
        if (State != LiveState.Live || _isUnaccepted || _sending is not null || _sinceSent < SendInterval || !_document!.Edits.HasWaiting)
            return;

        var edits = _document.Edits.StartSending(LiveBatchRules.MaxObjects, LiveBatchRules.MaxCells);
        _isUnaccepted = true;
        _sending = connection.EditAsync(format.Write(_document, edits) with { Number = ++_batchNumber, SeenSequence = _sequence });
        _sinceSent = _document.Edits.HasWaiting ? SendInterval : 0;
    }

    private void SendCursor()
    {
        if (State != LiveState.Live || _cursor == _sentCursor || _sinceCursor < SendInterval)
            return;

        _sentCursor = _cursor;
        _sinceCursor = 0;
        if (_people.TryGetValue(_editorId, out var me))
            _people[_editorId] = me with { Cursor = _cursor };
        _ = connection.MoveCursorAsync(_cursor);
    }

    private void LoseConnection()
    {
        _attempts = 0;
        Rejoin(0);
        ConnectionLost?.Invoke();
    }

    private void Rejoin(float delay)
    {
        State = LiveState.Waiting;
        _retryIn = delay;
        _people.Clear();
    }

    private void Join()
    {
        State = LiveState.Joining;
        _joining = connection.JoinAsync(new LiveJoinRequest(WorldDocumentType.Map, _document!.Id, _editorId));
    }

    private void FinishJoining(ApiResponse<LiveJoined> response)
    {
        if (response is { Succeeded: true, Value: { } joined })
        {
            Catch(joined);
            return;
        }

        if (response.MessageKey == WorldDocumentMessages.NotFound.Key)
        {
            Deleted?.Invoke(null);
            return;
        }

        if (response.MessageKey == ApiMessages.NotLoggedIn.Key || response.MessageKey == ApiMessages.Forbidden.Key)
        {
            State = LiveState.LoggedOut;
            LoginRefused?.Invoke(response);
            return;
        }

        _attempts = Math.Min(_attempts + 1, RetryDelays.Length - 1);
        Rejoin(RetryDelays[_attempts]);
    }

    private void Catch(LiveJoined joined)
    {
        try
        {
            var server = Read(joined);
            var edits = _document!.Edits;
            _sending = null;
            if (_isUnaccepted && joined.LastBatch >= _batchNumber)
                edits.Accept(joined.Sequence);
            else
                edits.ReturnSending();
            _isUnaccepted = false;

            if (joined.SessionId != _sessionId)
                edits.ReturnUnsaved(joined.SavedSequence, server.Get);
            foreach (var (key, value) in _document.DifferencesFrom(server))
                edits.ApplyRemote(key, value, joined.Sequence);
        }
        catch (Exception exception) when (exception is InvalidDataException or InvalidOperationException)
        {
            Unusable?.Invoke(exception.Message);
            return;
        }

        var renamed = joined.Name != _document.Name;
        Joined(joined);
        if (renamed)
            Renamed?.Invoke(joined.Name, string.Empty);
        ConnectionRestored?.Invoke();
    }

    private void Joined(LiveJoined joined)
    {
        State = LiveState.Live;
        _sessionId = joined.SessionId;
        _sequence = joined.Sequence;
        _attempts = 0;
        _sinceSent = SendInterval;
        _sentCursor = LiveCursor.None;
        ShowPeople(joined.People);
        NotesLoaded?.Invoke(joined.Notes);
    }

    private void ShowPeople(IReadOnlyList<LivePerson> people)
    {
        _people.Clear();
        foreach (var person in people)
            _people[person.EditorId] = person;
    }

    private MapDocument Read(LiveJoined joined) =>
        MapDocument.Open(joined.DocumentId, joined.Name, ServerMapFormat.Read(joined.Content, joined.Name, paths.Maps), tilesets, options.Value.UndoSteps);
}
