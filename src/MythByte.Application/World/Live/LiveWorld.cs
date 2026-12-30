using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MythByte.Application.World.Backups;
using MythByte.Domain.Repositories;
using MythByte.Shared.Localization;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;

namespace MythByte.Application.World.Live;

public class LiveWorld(
    IServiceScopeFactory scopes,
    ILiveEditors editors,
    IOptions<LiveEditingOptions> options,
    TimeProvider timeProvider,
    ILogger<LiveWorld> logger) : ILiveWorld
{
    private const int SaveAttempts = 3;

    private readonly ConcurrentDictionary<Guid, LiveDocument> _documents = [];
    private readonly ConcurrentDictionary<string, Guid> _openDocuments = [];
    private readonly SemaphoreSlim _loading = new(1, 1);

    public async Task<LiveJoined> JoinAsync(LiveUser user, LiveJoinRequest request)
    {
        request.Type.Validate();
        await LeaveAsync(user.ConnectionId);

        while (true)
        {
            var document = await LoadAsync(request);
            if (await JoinAsync(document, user, request.EditorId) is { } joined)
                return joined;

            await document.Saving.WaitAsync();
            document.Saving.Release();
        }
    }

    public async Task LeaveAsync(string connectionId)
    {
        if (!_openDocuments.TryRemove(connectionId, out var id) || !_documents.TryGetValue(id, out var document))
            return;

        await document.Editing.WaitAsync();
        try
        {
            if (document.Leave(connectionId, timeProvider.GetUtcNow()))
                Send(document.Connections, e => e.PeopleChanged(document.Id, document.People));
        }
        finally
        {
            document.Editing.Release();
        }
    }

    public async Task EditAsync(string connectionId, LiveBatch batch)
    {
        var document = OpenDocument(connectionId);
        await document.Editing.WaitAsync();
        try
        {
            RequireOpen(document);
            RequirePerson(document, connectionId);
            var applied = document.Apply(connectionId, batch, timeProvider.GetUtcNow());
            if (applied is not null)
                Send(document.Connections, e => e.Edited(document.Id, document.Sequence, applied), connectionId);

            Send([connectionId], e => e.Accepted(document.Id, batch.Number, document.Sequence));
        }
        finally
        {
            document.Editing.Release();
        }
    }

    public async Task MoveCursorAsync(string connectionId, LiveCursor cursor)
    {
        if (!LiveCursorRules.IsValid(cursor))
            throw TextErrors.Invalid(WorldDocumentMessages.EditInvalid);

        var document = OpenDocument(connectionId);
        await document.Editing.WaitAsync();
        try
        {
            var person = RequirePerson(document, connectionId);
            document.MoveCursor(connectionId, cursor);
            Send(document.Connections, e => e.CursorMoved(document.Id, person.EditorId, cursor), connectionId);
        }
        finally
        {
            document.Editing.Release();
        }
    }

    public async Task SaveAsync(Guid documentId)
    {
        if (!_documents.TryGetValue(documentId, out var document))
            return;

        await document.Saving.WaitAsync();
        try
        {
            await StoreAsync(document);
        }
        finally
        {
            document.Saving.Release();
        }
    }

    public async Task RenameAsync(Guid documentId, Func<Task<string>> rename, string by)
    {
        if (!_documents.TryGetValue(documentId, out var document))
        {
            await rename();
            return;
        }

        await document.Saving.WaitAsync();
        try
        {
            var name = await rename();
            await document.Editing.WaitAsync();
            try
            {
                if (document.Name == name)
                    return;

                document.Name = name;
                Send(document.Connections, e => e.Renamed(document.Id, name, by));
            }
            finally
            {
                document.Editing.Release();
            }
        }
        finally
        {
            document.Saving.Release();
        }
    }

    public async Task DeleteAsync(Guid documentId, Func<Task> delete, string by)
    {
        if (!_documents.TryGetValue(documentId, out var document))
        {
            await delete();
            return;
        }

        await document.Saving.WaitAsync();
        try
        {
            await SetClosedAsync(document, true);
            try
            {
                await StoreAsync(document);
                await delete();
            }
            catch
            {
                await SetClosedAsync(document, false);
                throw;
            }

            _documents.TryRemove(documentId, out _);
            Send(document.Connections, e => e.Deleted(document.Id, by));
        }
        finally
        {
            document.Saving.Release();
        }
    }

    public async Task SaveAllAsync()
    {
        foreach (var id in _documents.Keys)
            await SaveAsync(id);
    }

    public async Task RestoreAsync(Guid? documentId, Func<Task<WorldRestore>> restore, string by)
    {
        await _loading.WaitAsync();
        var held = new List<LiveDocument>();
        try
        {
            foreach (var document in _documents.Values.Where(d => documentId is null || d.Id == documentId))
            {
                await document.Saving.WaitAsync();
                held.Add(document);
            }

            var open = held.Where(d => _documents.ContainsKey(d.Id)).ToList();
            try
            {
                foreach (var document in open)
                {
                    await SetClosedAsync(document, true);
                    await StoreAsync(document);
                }

                Forget(open, await restore(), by);
            }
            finally
            {
                foreach (var document in open.Where(d => _documents.ContainsKey(d.Id)))
                    await SetClosedAsync(document, false);
            }
        }
        finally
        {
            foreach (var document in held)
                document.Saving.Release();
            _loading.Release();
        }
    }

    public async Task SaveChangesAsync(bool unloadIdle = true)
    {
        foreach (var document in _documents.Values)
        {
            await document.Saving.WaitAsync();
            try
            {
                await StoreAsync(document);
                if (unloadIdle)
                    await UnloadIdleAsync(document);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Saving live document {DocumentId} failed; trying again later", document.Id);
            }
            finally
            {
                document.Saving.Release();
            }
        }
    }

    private void Forget(IEnumerable<LiveDocument> documents, WorldRestore restored, string by)
    {
        foreach (var document in documents)
        {
            var isRemoved = restored.Removed.Contains(document.Id);
            if (!isRemoved && !restored.Changed.Contains(document.Id))
                continue;

            _documents.TryRemove(document.Id, out _);
            Send(document.Connections, e => isRemoved ? e.Deleted(document.Id, by) : e.Restored(document.Id, by));
        }
    }

    private async Task<LiveJoined?> JoinAsync(LiveDocument document, LiveUser user, Guid editorId)
    {
        await document.Editing.WaitAsync();
        try
        {
            if (document.IsClosed)
                return null;

            var joined = document.Join(user, editorId);
            _openDocuments[user.ConnectionId] = document.Id;
            Send(document.Connections, e => e.PeopleChanged(document.Id, document.People), user.ConnectionId);

            return joined;
        }
        finally
        {
            document.Editing.Release();
        }
    }

    private async Task<LiveDocument> LoadAsync(LiveJoinRequest request)
    {
        if (_documents.TryGetValue(request.DocumentId, out var loaded))
            return loaded;

        await _loading.WaitAsync();
        try
        {
            if (_documents.TryGetValue(request.DocumentId, out loaded))
                return loaded;

            using var scope = scopes.CreateScope();
            var stored = await scope.ServiceProvider.GetRequiredService<IWorldDocumentRepository>().FindAsync(request.Type.ToKind(), request.DocumentId)
                ?? throw TextErrors.NotFound(WorldDocumentMessages.NotFound);
            ILiveContent content = request.Type == WorldDocumentType.Map ? LiveMap.Read(stored.Content) : LiveNodes.Read(stored.Content);
            loaded = new LiveDocument(stored.Id, stored.Name, stored.Version, content, timeProvider.GetUtcNow());
            _documents[stored.Id] = loaded;

            return loaded;
        }
        finally
        {
            _loading.Release();
        }
    }

    private async Task StoreAsync(LiveDocument document)
    {
        string content;
        int sequence;
        Guid? userId;
        await document.Editing.WaitAsync();
        try
        {
            if (!document.HasChanges)
                return;

            (content, sequence, userId) = document.Snapshot();
        }
        finally
        {
            document.Editing.Release();
        }

        for (var attempt = 1; ; attempt++)
        {
            using var scope = scopes.CreateScope();
            var documents = scope.ServiceProvider.GetRequiredService<IWorldDocumentRepository>();
            if (await documents.GetByIdAsync(document.Id) is not { } stored)
                throw TextErrors.NotFound(WorldDocumentMessages.NotFound);

            stored.Content = content;
            stored.Version = sequence;
            stored.EditorId = userId;
            if (await documents.TrySaveAsync())
                break;

            if (attempt == SaveAttempts)
                throw new InvalidOperationException($"Document {document.Id} keeps being changed by something else.");
        }

        await document.Editing.WaitAsync();
        try
        {
            document.MarkSaved(sequence);
            Send(document.Connections, e => e.Saved(document.Id, sequence));
        }
        finally
        {
            document.Editing.Release();
        }
    }

    private async Task UnloadIdleAsync(LiveDocument document)
    {
        await document.Editing.WaitAsync();
        try
        {
            if (!document.IsEmpty || document.HasChanges || timeProvider.GetUtcNow() - document.LastUsed < TimeSpan.FromMinutes(options.Value.KeepMinutes))
                return;

            document.IsClosed = true;
            _documents.TryRemove(document.Id, out _);
        }
        finally
        {
            document.Editing.Release();
        }
    }

    private static async Task SetClosedAsync(LiveDocument document, bool closed)
    {
        await document.Editing.WaitAsync();
        document.IsClosed = closed;
        document.Editing.Release();
    }

    private LiveDocument OpenDocument(string connectionId) =>
        _openDocuments.TryGetValue(connectionId, out var id) && _documents.TryGetValue(id, out var document)
            ? document
            : throw TextErrors.NotFound(WorldDocumentMessages.NotFound);

    private static LivePerson RequirePerson(LiveDocument document, string connectionId) =>
        document.PersonOf(connectionId) ?? throw TextErrors.NotFound(WorldDocumentMessages.NotFound);

    private static void RequireOpen(LiveDocument document)
    {
        if (document.IsClosed)
            throw TextErrors.NotFound(WorldDocumentMessages.NotFound);
    }

    private void Send(IReadOnlyList<string> connections, Func<ILiveEditor, Task> message, string? except = null)
    {
        var receivers = connections.Where(c => c != except).ToList();
        if (receivers.Count > 0)
            _ = ObserveAsync(message(editors.Of(receivers)));
    }

    private async Task ObserveAsync(Task sending)
    {
        try
        {
            await sending;
        }
        catch (Exception exception)
        {
            logger.LogDebug(exception, "A live message was not delivered");
        }
    }
}
