using System.Diagnostics.CodeAnalysis;
using MythByte.Application.World.Live;
using MythByte.MapEditor.Live;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.World.Live;
using MythByte.Shared.World.Notes;

namespace MythByte.UnitTests.MapEditor;

public sealed class FakeLiveConnection(LiveTestServer server, string name) : ILiveConnection, ILiveEditor
{
    private readonly Queue<LiveEvent> _events = [];
    private readonly Queue<LiveEvent> _delayedEvents = [];
    private readonly Queue<(LiveBatch Batch, TaskCompletionSource<ApiResponse<bool>> Answer)> _delayedBatches = [];
    private string _connectionId = Guid.NewGuid().ToString();
    private bool _isConnected;

    public bool IsReachable { get; set; } = true;
    public bool IsDelayed { get; set; }
    public TextMessage? JoinFailure { get; set; }
    public List<LiveBatch> Sent { get; } = [];

    public bool TryRead([NotNullWhen(true)] out LiveEvent? next) => _events.TryDequeue(out next);

    public async Task<ApiResponse<LiveJoined>> JoinAsync(LiveJoinRequest request)
    {
        if (!IsReachable)
            return ApiResponse<LiveJoined>.Fail(ApiMessages.ServerUnreachable);
        if (JoinFailure is not null)
            return ApiResponse<LiveJoined>.Fail(JoinFailure);

        while (DeliverBatch())
        {
        }

        DeliverEvents();
        _isConnected = true;
        server.Receivers[_connectionId] = this;
        try
        {
            var joined = await server.World.JoinAsync(new LiveUser(_connectionId, Guid.NewGuid(), name), request);
            return ApiResponse<LiveJoined>.Ok(joined with { Notes = server.NotesOf(joined.DocumentId) });
        }
        catch (KeyNotFoundException exception)
        {
            return ApiResponse<LiveJoined>.Fail(TextErrors.TextOf(exception)!);
        }
    }

    public Task<ApiResponse<bool>> EditAsync(LiveBatch batch)
    {
        if (!_isConnected)
            return Task.FromResult(ApiResponse<bool>.Fail(ApiMessages.ServerUnreachable));

        Sent.Add(batch);
        var answer = new TaskCompletionSource<ApiResponse<bool>>();
        _delayedBatches.Enqueue((batch, answer));
        if (!IsDelayed)
            DeliverBatch();

        return answer.Task;
    }

    public Task MoveCursorAsync(LiveCursor cursor) => _isConnected ? server.World.MoveCursorAsync(_connectionId, cursor) : Task.CompletedTask;

    public Task StopAsync()
    {
        Drop(true);
        return Task.CompletedTask;
    }

    public bool DeliverBatch()
    {
        if (!_delayedBatches.TryDequeue(out var next))
            return false;

        try
        {
            server.World.EditAsync(_connectionId, next.Batch).GetAwaiter().GetResult();
            next.Answer.SetResult(ApiResponse<bool>.Ok(true));
        }
        catch (Exception exception) when (TextErrors.TextOf(exception) is { } text)
        {
            next.Answer.SetResult(ApiResponse<bool>.Fail(text));
        }

        return true;
    }

    public bool DeliverEvent()
    {
        if (!_delayedEvents.TryDequeue(out var next))
            return false;

        _events.Enqueue(next);
        return true;
    }

    public void DeliverEvents()
    {
        while (DeliverEvent())
        {
        }
    }

    public void Drop(bool batchesArrive)
    {
        if (!_isConnected)
            return;

        while (batchesArrive && DeliverBatch())
        {
        }

        foreach (var (_, answer) in _delayedBatches)
            answer.SetResult(ApiResponse<bool>.Fail(ApiMessages.ServerUnreachable));
        _delayedBatches.Clear();
        _delayedEvents.Clear();
        _isConnected = false;
        server.Receivers.Remove(_connectionId);
        server.World.LeaveAsync(_connectionId).GetAwaiter().GetResult();
        _connectionId = Guid.NewGuid().ToString();
        _events.Enqueue(new LiveEvent.Disconnected());
    }

    public Task Edited(Guid documentId, int sequence, LiveBatch batch) => Add(new LiveEvent.Edited(documentId, sequence, batch));

    public Task Accepted(Guid documentId, int number, int sequence) => Add(new LiveEvent.Accepted(documentId, number, sequence));

    public Task Saved(Guid documentId, int sequence) => Add(new LiveEvent.Saved(documentId, sequence));

    public Task PeopleChanged(Guid documentId, IReadOnlyList<LivePerson> people) => Add(new LiveEvent.PeopleChanged(documentId, people));

    public Task CursorMoved(Guid documentId, Guid editorId, LiveCursor cursor) => Add(new LiveEvent.CursorMoved(documentId, editorId, cursor));

    public Task Renamed(Guid documentId, string newName, string by) => Add(new LiveEvent.Renamed(documentId, newName, by));

    public Task Deleted(Guid documentId, string by) => Add(new LiveEvent.Deleted(documentId, by));

    public Task NoteChanged(Guid documentId, MapNoteResponse note) => Add(new LiveEvent.NoteChanged(documentId, note));

    public Task NoteDeleted(Guid documentId, Guid noteId) => Add(new LiveEvent.NoteDeleted(documentId, noteId));

    private Task Add(LiveEvent next)
    {
        (IsDelayed ? _delayedEvents : _events).Enqueue(next);
        return Task.CompletedTask;
    }
}
