using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MythByte.Application.World.Live;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.World.Live;
using MythByte.Shared.World.Notes;

namespace MythByte.UnitTests.MapEditor;

public sealed class LiveTestServer : ILiveEditors
{
    private readonly FakeDeveloperApi _api;

    public LiveTestServer(FakeDeveloperApi api)
    {
        _api = api;
        World = Start();
        api.NoteChanged += note => Tell(note.MapId, e => e.NoteChanged(note.MapId, note));
        api.NoteDeleted += note => Tell(note.MapId, e => e.NoteDeleted(note.MapId, note.Id));
    }

    public LiveWorld World { get; private set; }
    public Dictionary<string, ILiveEditor> Receivers { get; } = [];

    public FakeLiveConnection Connect(string name) => new(this, name);

    public void RestartWithoutSaving() => World = Start();

    public ILiveEditor Of(IReadOnlyList<string> connectionIds) => new Everyone(connectionIds.Where(Receivers.ContainsKey).Select(c => Receivers[c]).ToList());

    public IReadOnlyList<MapNoteResponse> NotesOf(Guid mapId) => _api.Notes.Where(n => n.MapId == mapId).ToList();

    private void Tell(Guid mapId, Func<ILiveEditor, Task> message) => World.TellAsync(mapId, message).GetAwaiter().GetResult();

    private LiveWorld Start()
    {
        var services = new ServiceCollection().AddScoped(_ => Repository()).BuildServiceProvider();
        var options = Microsoft.Extensions.Options.Options.Create(new LiveEditingOptions { SaveSeconds = 1, KeepMinutes = 10 });
        return new LiveWorld(services.GetRequiredService<IServiceScopeFactory>(), this, options, TimeProvider.System, NullLogger<LiveWorld>.Instance);
    }

    private IWorldDocumentRepository Repository()
    {
        WorldDocument? loaded = null;
        var repository = new Mock<IWorldDocumentRepository>();
        repository.Setup(r => r.FindAsync(WorldDocumentKind.Map, It.IsAny<Guid>(), false)).ReturnsAsync((WorldDocumentKind _, Guid id, bool _) => loaded = Find(id));
        repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Guid id) => loaded = Find(id));
        repository.Setup(r => r.TrySaveAsync()).ReturnsAsync(() =>
        {
            _api.Store(loaded!.Id, loaded.Version, loaded.Content);
            return true;
        });
        return repository.Object;
    }

    private WorldDocument? Find(Guid id) =>
        _api.Documents.FirstOrDefault(d => d.Id == id) is { } document
            ? new WorldDocument { Id = document.Id, Name = document.Name, Content = document.Content, Version = document.Version }
            : null;

    private sealed class Everyone(IReadOnlyList<ILiveEditor> editors) : ILiveEditor
    {
        public Task Edited(Guid documentId, int sequence, LiveBatch batch) => All(e => e.Edited(documentId, sequence, batch));

        public Task Accepted(Guid documentId, int number, int sequence) => All(e => e.Accepted(documentId, number, sequence));

        public Task Saved(Guid documentId, int sequence) => All(e => e.Saved(documentId, sequence));

        public Task PeopleChanged(Guid documentId, IReadOnlyList<LivePerson> people) => All(e => e.PeopleChanged(documentId, people));

        public Task CursorMoved(Guid documentId, Guid editorId, LiveCursor cursor) => All(e => e.CursorMoved(documentId, editorId, cursor));

        public Task Renamed(Guid documentId, string name, string by) => All(e => e.Renamed(documentId, name, by));

        public Task Deleted(Guid documentId, string by) => All(e => e.Deleted(documentId, by));

        public Task NoteChanged(Guid documentId, MapNoteResponse note) => All(e => e.NoteChanged(documentId, note));

        public Task NoteDeleted(Guid documentId, Guid noteId) => All(e => e.NoteDeleted(documentId, noteId));

        private Task All(Func<ILiveEditor, Task> send) => Task.WhenAll(editors.Select(send));
    }
}
