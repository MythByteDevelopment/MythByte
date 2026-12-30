using System.Net;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Services;
using MythByte.Infrastructure.Persistence;
using MythByte.IntegrationTests.Accounts;
using MythByte.MapEditor.Live;
using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;
using MythByte.Shared.World.Notes;

namespace MythByte.IntegrationTests.World;

public class MapNotesControllerTests : IDisposable
{
    private const string Password = "Secret123";
    private const string Map = """{"type":"map","width":2,"height":2,"layers":[]}""";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private readonly AuthApiFactory _factory = new();
    private readonly List<LiveConnection> _connections = [];

    public void Dispose()
    {
        foreach (var connection in _connections)
            connection.Dispose();
        _factory.Dispose();
    }

    private async Task<DeveloperApi> LogInAsync(string username, UserRole role = UserRole.Developer)
    {
        var api = new DeveloperApi(_factory.CreateClient());
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();
            context.Users.Add(new User
            {
                Username = username,
                Email = $"{username}@example.com",
                HashedPassword = scope.ServiceProvider.GetRequiredService<IPassword>().Hash(Password),
                Role = role
            });
            await context.SaveChangesAsync();
        }

        Assert.True((await api.LoginAsync(new LoginRequest { Login = username, Password = Password })).Succeeded);
        return api;
    }

    private static async Task<Guid> CreateMapAsync(DeveloperApi api, string name = "town") =>
        (await api.CreateAsync(WorldDocumentType.Map, new CreateWorldDocumentRequest { Name = name, Content = Map })).Value!.Id;

    private static async Task<MapNoteResponse> PlaceAsync(DeveloperApi api, Guid mapId, string text = "Fix the well") =>
        (await api.CreateNoteAsync(new CreateMapNoteRequest { MapId = mapId, Area = new MapNoteArea { X = 1, Y = 0, Width = 1, Height = 2 }, Text = text })).Value!;

    private async Task<(LiveConnection Connection, LiveJoined Joined)> JoinAsync(DeveloperApi api, Guid mapId)
    {
        var connection = new LiveConnection(api, _factory.Server.BaseAddress.ToString(), Timeout, options =>
        {
            options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            options.Transports = HttpTransportType.LongPolling;
        });
        _connections.Add(connection);
        return (connection, (await connection.JoinAsync(new LiveJoinRequest(WorldDocumentType.Map, mapId, Guid.NewGuid()))).Value!);
    }

    private static async Task<T> NextAsync<T>(LiveConnection connection) where T : LiveEvent
    {
        var end = DateTime.UtcNow + Timeout;
        while (DateTime.UtcNow < end)
        {
            while (connection.TryRead(out var next))
            {
                if (next is T found)
                    return found;
            }

            await Task.Delay(10);
        }

        throw new TimeoutException($"No {typeof(T).Name} came.");
    }

    [Theory]
    [InlineData(UserRole.Player, false)]
    [InlineData(UserRole.Moderator, false)]
    [InlineData(UserRole.Developer, true)]
    [InlineData(UserRole.Admin, true)]
    public async Task Endpoints_PerRole_AllowOnlyDevelopersAndAdmins(UserRole role, bool allowed)
    {
        var api = await LogInAsync("mira", role);
        var id = Guid.NewGuid();
        var text = new MapNoteTextRequest { Text = "x" };

        string?[] keys =
        [
            (await api.ListNotesAsync()).MessageKey,
            (await api.ListTeamAsync()).MessageKey,
            (await api.CreateNoteAsync(new CreateMapNoteRequest { MapId = id, Text = "x" })).MessageKey,
            (await api.EditNoteAsync(id, text)).MessageKey,
            (await api.MoveNoteAsync(id, new MapNoteArea())).MessageKey,
            (await api.AssignNoteAsync(id, new AssignMapNoteRequest())).MessageKey,
            (await api.ResolveNoteAsync(id, new ResolveMapNoteRequest())).MessageKey,
            (await api.ReplyToNoteAsync(id, text)).MessageKey,
            (await api.DeleteNoteAsync(id)).MessageKey
        ];

        if (allowed)
            Assert.DoesNotContain(ApiMessages.Forbidden.Key, keys);
        else
            Assert.All(keys, k => Assert.Equal(ApiMessages.Forbidden.Key, k));
    }

    [Fact]
    public async Task List_NotLoggedIn_ReturnsUnauthorized()
    {
        var response = await _factory.CreateClient().GetAsync("/api/world/notes");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Note_EveryChange_IsStoredWithWhoAndWhen()
    {
        var mira = await LogInAsync("mira");
        var tom = await LogInAsync("tom");
        var note = await PlaceAsync(mira, await CreateMapAsync(mira));
        Assert.Equal(("mira", "town", 1, 0, 1, 2), (note.Author, note.MapName, note.X, note.Y, note.Width, note.Height));
        Assert.InRange(note.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));

        await tom.EditNoteAsync(note.Id, new MapNoteTextRequest { Text = "Fix the old well" });
        await tom.MoveNoteAsync(note.Id, new MapNoteArea { X = 0, Y = 1 });
        await mira.AssignNoteAsync(note.Id, new AssignMapNoteRequest { AccountId = tom.Account!.Id });
        await tom.ReplyToNoteAsync(note.Id, new MapNoteTextRequest { Text = "On it" });
        await mira.ReplyToNoteAsync(note.Id, new MapNoteTextRequest { Text = "Thanks" });
        await tom.ResolveNoteAsync(note.Id, new ResolveMapNoteRequest { Resolved = true });

        var stored = Assert.Single((await mira.ListNotesAsync()).Value!);
        Assert.Equal(("Fix the old well", "mira", "tom", "tom", 7), (stored.Text, stored.Author, stored.Assignee, stored.ResolvedBy, stored.Version));
        Assert.Equal((0, 1, 1, 1), (stored.X, stored.Y, stored.Width, stored.Height));
        Assert.Equal([("tom", "On it"), ("mira", "Thanks")], stored.Replies.Select(r => (r.Author, r.Text)));
        Assert.NotNull(stored.ResolvedAt);
        Assert.Null((await mira.ResolveNoteAsync(note.Id, new ResolveMapNoteRequest())).Value!.ResolvedAt);
        Assert.Null((await mira.AssignNoteAsync(note.Id, new AssignMapNoteRequest())).Value!.Assignee);
    }

    [Fact]
    public async Task List_DeletedNotesAndMaps_AreLeftOutUntilTheMapIsBack()
    {
        var mira = await LogInAsync("mira");
        var town = await CreateMapAsync(mira);
        var cave = await CreateMapAsync(mira, "cave");
        var removed = await PlaceAsync(mira, town, "Removed");
        await PlaceAsync(mira, town, "Town");
        var hidden = await PlaceAsync(mira, cave, "Cave");

        await mira.DeleteNoteAsync(removed.Id);
        await mira.DeleteAsync(WorldDocumentType.Map, cave);

        Assert.Equal(["Town"], (await mira.ListNotesAsync()).Value!.Select(n => n.Text));
        Assert.Equal(MapNoteMessages.NotFound.Key, (await mira.EditNoteAsync(hidden.Id, new MapNoteTextRequest { Text = "x" })).MessageKey);
        Assert.Equal(WorldDocumentMessages.NotFound.Key, (await mira.CreateNoteAsync(new CreateMapNoteRequest { MapId = cave, Text = "x" })).MessageKey);
        await mira.RestoreAsync(WorldDocumentType.Map, cave);
        Assert.Equal(["Cave", "Town"], (await mira.ListNotesAsync()).Value!.Select(n => n.Text).Order());
    }

    [Fact]
    public async Task Team_AllRoles_HasOnlyDevelopersAndAdmins()
    {
        var mira = await LogInAsync("mira");
        await LogInAsync("player", UserRole.Player);
        await LogInAsync("mod", UserRole.Moderator);
        await LogInAsync("boss", UserRole.Admin);

        Assert.Equal(["boss", "mira"], (await mira.ListTeamAsync()).Value!.Select(t => t.Username));
    }

    [Fact]
    public async Task Create_NotValid_ReturnsTheReason()
    {
        var mira = await LogInAsync("mira");
        var map = await CreateMapAsync(mira);

        Assert.Equal(MapNoteMessages.TextInvalid.Key, (await mira.CreateNoteAsync(new CreateMapNoteRequest { MapId = map, Text = " " })).MessageKey);
        Assert.Equal(MapNoteMessages.AreaInvalid.Key, (await mira.CreateNoteAsync(new CreateMapNoteRequest { MapId = map, Text = "x", Area = new MapNoteArea { X = -1 } })).MessageKey);
    }

    [Fact]
    public async Task Live_NotesOfOthers_ArriveOnTheOpenMapOnly()
    {
        var mira = await LogInAsync("mira");
        var town = await CreateMapAsync(mira);
        var cave = await CreateMapAsync(mira, "cave");
        var existing = await PlaceAsync(mira, town, "Already there");
        await PlaceAsync(mira, cave, "Elsewhere");
        var (connection, joined) = await JoinAsync(await LogInAsync("tom"), town);
        Assert.Equal(["Already there"], joined.Notes.Select(n => n.Text));

        await PlaceAsync(mira, cave, "Elsewhere too");
        await mira.ReplyToNoteAsync(existing.Id, new MapNoteTextRequest { Text = "Look" });
        await mira.DeleteNoteAsync(existing.Id);

        var changed = (await NextAsync<LiveEvent.NoteChanged>(connection)).Note;
        Assert.Equal((existing.Id, "Look", DateTimeKind.Utc), (changed.Id, Assert.Single(changed.Replies).Text, changed.CreatedAt.Kind));
        Assert.Equal(existing.Id, (await NextAsync<LiveEvent.NoteDeleted>(connection)).NoteId);
    }

    [Fact]
    public async Task Notes_OnAMap_NeverBecomePartOfTheMap()
    {
        var mira = await LogInAsync("mira");
        var map = await CreateMapAsync(mira);
        var before = (await mira.GetAsync(WorldDocumentType.Map, map)).Value!;
        var (_, joined) = await JoinAsync(mira, map);

        var note = await PlaceAsync(mira, map, "Secret plan");
        await mira.ReplyToNoteAsync(note.Id, new MapNoteTextRequest { Text = "Secret reply" });

        var after = (await mira.GetAsync(WorldDocumentType.Map, map)).Value!;
        Assert.Equal((before.Version, before.Content), (after.Version, after.Content));
        Assert.DoesNotContain("Secret", joined.Content);
    }
}
