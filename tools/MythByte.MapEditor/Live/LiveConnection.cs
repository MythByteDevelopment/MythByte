using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR.Client;
using MythByte.Shared.Api;
using MythByte.Shared.Responses;
using MythByte.Shared.World.Live;

namespace MythByte.MapEditor.Live;

public sealed class LiveConnection : ILiveConnection, IDisposable
{
    private static readonly TimeSpan DisposeTimeout = TimeSpan.FromSeconds(2);

    private readonly ConcurrentQueue<LiveEvent> _events = [];
    private readonly HubConnection _hub;
    private readonly TimeSpan _timeout;

    public LiveConnection(IDeveloperApi api, string baseUrl, TimeSpan timeout, Action<HttpConnectionOptions>? configure = null)
    {
        _timeout = timeout;
        _hub = new HubConnectionBuilder()
            .WithUrl(new Uri(new Uri(baseUrl.TrimEnd('/') + "/"), LiveHub.Path), options =>
            {
                options.AccessTokenProvider = () => Task.FromResult(api.Token);
                configure?.Invoke(options);
            })
            .Build();
        _hub.ServerTimeout = LiveHub.Timeout;
        _hub.KeepAliveInterval = LiveHub.KeepAlive;

        _hub.On<Guid, int, LiveBatch>(nameof(ILiveEditor.Edited), (id, sequence, batch) => _events.Enqueue(new LiveEvent.Edited(id, sequence, batch)));
        _hub.On<Guid, int, int>(nameof(ILiveEditor.Accepted), (id, number, sequence) => _events.Enqueue(new LiveEvent.Accepted(id, number, sequence)));
        _hub.On<Guid, int>(nameof(ILiveEditor.Saved), (id, sequence) => _events.Enqueue(new LiveEvent.Saved(id, sequence)));
        _hub.On<Guid, IReadOnlyList<LivePerson>>(nameof(ILiveEditor.PeopleChanged), (id, people) => _events.Enqueue(new LiveEvent.PeopleChanged(id, people)));
        _hub.On<Guid, Guid, LiveCursor>(nameof(ILiveEditor.CursorMoved), (id, editorId, cursor) => _events.Enqueue(new LiveEvent.CursorMoved(id, editorId, cursor)));
        _hub.On<Guid, string, string>(nameof(ILiveEditor.Renamed), (id, name, by) => _events.Enqueue(new LiveEvent.Renamed(id, name, by)));
        _hub.On<Guid, string>(nameof(ILiveEditor.Deleted), (id, by) => _events.Enqueue(new LiveEvent.Deleted(id, by)));
        _hub.On<Guid, string>(nameof(ILiveEditor.Restored), (id, by) => _events.Enqueue(new LiveEvent.Restored(id, by)));
        _hub.Closed += _ =>
        {
            _events.Enqueue(new LiveEvent.Disconnected());
            return Task.CompletedTask;
        };
    }

    public bool TryRead([NotNullWhen(true)] out LiveEvent? next) => _events.TryDequeue(out next);

    public async Task<ApiResponse<LiveJoined>> JoinAsync(LiveJoinRequest request)
    {
        try
        {
            using var timeout = new CancellationTokenSource(_timeout);
            if (_hub.State == HubConnectionState.Disconnected)
            {
                _events.Clear();
                await _hub.StartAsync(timeout.Token).ConfigureAwait(false);
            }

            return await _hub.InvokeAsync<ApiResponse<LiveJoined>>(LiveHub.Join, request, timeout.Token).ConfigureAwait(false);
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            return ApiResponse<LiveJoined>.Fail(ApiMessages.NotLoggedIn);
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Forbidden)
        {
            return ApiResponse<LiveJoined>.Fail(ApiMessages.Forbidden);
        }
        catch (Exception)
        {
            return ApiResponse<LiveJoined>.Fail(ApiMessages.ServerUnreachable);
        }
    }

    public async Task<ApiResponse<bool>> EditAsync(LiveBatch batch)
    {
        try
        {
            return await _hub.InvokeAsync<ApiResponse<bool>>(LiveHub.Edit, batch).ConfigureAwait(false);
        }
        catch (Exception)
        {
            return ApiResponse<bool>.Fail(ApiMessages.ServerUnreachable);
        }
    }

    public async Task MoveCursorAsync(LiveCursor cursor)
    {
        try
        {
            await _hub.SendAsync(LiveHub.MoveCursor, cursor).ConfigureAwait(false);
        }
        catch (Exception)
        {
            return;
        }
    }

    public async Task LeaveAsync()
    {
        try
        {
            await _hub.SendAsync(LiveHub.Leave).ConfigureAwait(false);
        }
        catch (Exception)
        {
            return;
        }
    }

    public Task StopAsync() => _hub.StopAsync();

    public void Dispose() => _hub.DisposeAsync().AsTask().Wait(DisposeTimeout);
}
