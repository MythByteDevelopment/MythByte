using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MythByte.API.Live;
using MythByte.Application.World.Live;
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
using MythByte.Shared.World.Backups;
using MythByte.Shared.World.Live;

namespace MythByte.IntegrationTests.World;

public class WorldHubTests : IDisposable
{
    private const string Password = "Secret123";
    private const string Map = """{"type":"map","width":2,"height":2,"layers":[]}""";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private readonly AuthApiFactory _factory = new() { PermitLimit = 20 };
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

    private LiveConnection Connect(IDeveloperApi api, HttpTransportType transport = HttpTransportType.LongPolling)
    {
        var connection = new LiveConnection(api, _factory.Server.BaseAddress.ToString(), Timeout, options =>
        {
            options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            options.WebSocketFactory = async (context, cancellationToken) =>
            {
                var client = _factory.Server.CreateWebSocketClient();
                client.ConfigureRequest = request => request.Headers.Authorization = "Bearer " + api.Token;
                return await client.ConnectAsync(context.Uri, cancellationToken);
            };
            options.Transports = transport;
        });
        _connections.Add(connection);
        return connection;
    }

    private static LiveJoinRequest Request(Guid id) => new(WorldDocumentType.Map, id, Guid.NewGuid());

    private static LiveBatch Paint(int number, int index) => new()
    {
        Number = number,
        Tilesets = [new LiveTileset("../Tilesets/grass.tsj", "grass", 8)],
        Tiles = [new LiveTile(0, 3, "water", 0x80000000)],
        TileEdits = [new LiveTileEdit("Ground", [index, 1, 0], false)]
    };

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

    private static async Task<Guid> CreateMapAsync(DeveloperApi api) =>
        (await api.CreateAsync(WorldDocumentType.Map, new CreateWorldDocumentRequest { Name = "town", Content = Map })).Value!.Id;

    [Theory]
    [InlineData(UserRole.Player, false)]
    [InlineData(UserRole.Moderator, false)]
    [InlineData(UserRole.Developer, true)]
    [InlineData(UserRole.Admin, true)]
    public async Task Join_PerRole_AllowsOnlyDevelopersAndAdmins(UserRole role, bool allowed)
    {
        var id = await CreateMapAsync(await LogInAsync("owner"));
        var api = await LogInAsync("mira", role);

        var response = await Connect(api).JoinAsync(Request(id));

        Assert.Equal(allowed, response.Succeeded);
        Assert.Equal(allowed ? null : ApiMessages.Forbidden.Key, response.MessageKey);
    }

    [Fact]
    public async Task Join_NotLoggedIn_AsksToLogIn()
    {
        var response = await Connect(new DeveloperApi(_factory.CreateClient())).JoinAsync(Request(Guid.NewGuid()));

        Assert.Equal(ApiMessages.NotLoggedIn.Key, response.MessageKey);
    }

    [Fact]
    public async Task Join_UnknownMap_ReturnsNotFound()
    {
        var response = await Connect(await LogInAsync("mira")).JoinAsync(Request(Guid.NewGuid()));

        Assert.Equal((WorldDocumentMessages.NotFound.Key, "This no longer exists on the server. It may have been deleted."), (response.MessageKey, response.Message));
    }

    [Theory]
    [InlineData(HttpTransportType.WebSockets)]
    [InlineData(HttpTransportType.LongPolling)]
    public async Task Edit_TwoPeople_ReachesTheOtherAndTheDatabase(HttpTransportType transport)
    {
        var miraApi = await LogInAsync("mira");
        var id = await CreateMapAsync(miraApi);
        var mira = Connect(miraApi, transport);
        var tom = Connect(await LogInAsync("tom"), transport);
        Assert.Single((await mira.JoinAsync(Request(id))).Value!.People);
        var joined = (await tom.JoinAsync(Request(id))).Value!;
        Assert.Equal(["mira", "tom"], joined.People.Select(p => p.Name));

        Assert.True((await tom.EditAsync(Paint(1, 2))).Succeeded);
        await tom.MoveCursorAsync(new LiveCursor("Ground", 1, 0));

        var edited = await NextAsync<LiveEvent.Edited>(mira);
        Assert.Equal((2, 0x80000000u, "water"), (edited.Sequence, edited.Batch.Tiles[0].Flip, edited.Batch.Tiles[0].Name));
        Assert.Equal([2, 1, 0], edited.Batch.TileEdits[0].Runs);
        Assert.Equal(new LiveCursor("Ground", 1, 0), (await NextAsync<LiveEvent.CursorMoved>(mira)).Cursor);
        Assert.Equal(2, (await NextAsync<LiveEvent.Accepted>(tom)).Sequence);
        Assert.Equal(2, (await NextAsync<LiveEvent.Saved>(tom)).Sequence);
        var stored = (await miraApi.GetAsync(WorldDocumentType.Map, id)).Value!;
        Assert.Equal((2, "tom"), (stored.Version, stored.UpdatedBy));
        Assert.Contains("2147483652", stored.Content);
    }

    [Fact]
    public async Task Edit_ManyInARow_AreNotRateLimitedAndStayInOrder()
    {
        var api = await LogInAsync("mira");
        var id = await CreateMapAsync(api);
        var mira = Connect(api);
        var tom = Connect(await LogInAsync("tom"));
        await mira.JoinAsync(Request(id));
        await tom.JoinAsync(Request(id));

        for (var number = 1; number <= 60; number++)
            Assert.True((await mira.EditAsync(Paint(number, number % 4))).Succeeded);

        for (var sequence = 2; sequence <= 61; sequence++)
            Assert.Equal(sequence, (await NextAsync<LiveEvent.Edited>(tom)).Sequence);
    }

    [Fact]
    public async Task Edit_NotUsable_ReturnsTheReason()
    {
        var api = await LogInAsync("mira");
        var id = await CreateMapAsync(api);
        var mira = Connect(api);
        await mira.JoinAsync(Request(id));

        var response = await mira.EditAsync(Paint(1, 9));

        Assert.Equal(WorldDocumentMessages.EditInvalid.Key, response.MessageKey);
    }

    [Fact]
    public async Task RenameAndDelete_OpenMap_TellsEveryoneAndKeepsTheLastEdits()
    {
        var api = await LogInAsync("mira");
        var id = await CreateMapAsync(api);
        var tom = Connect(await LogInAsync("tom"));
        await tom.JoinAsync(Request(id));
        await tom.EditAsync(Paint(1, 0));

        await api.RenameAsync(WorldDocumentType.Map, id, new RenameWorldDocumentRequest { Name = "village" });
        await tom.EditAsync(Paint(2, 1));
        Assert.True((await api.DeleteAsync(WorldDocumentType.Map, id)).Succeeded);

        Assert.Equal(("village", "mira"), await NextAsync<LiveEvent.Renamed>(tom) is var renamed ? (renamed.Name, renamed.By) : default);
        Assert.Equal("mira", (await NextAsync<LiveEvent.Deleted>(tom)).By);
        Assert.Equal(WorldDocumentMessages.NotFound.Key, (await tom.EditAsync(Paint(3, 0))).MessageKey);
        await api.RestoreAsync(WorldDocumentType.Map, id);
        var restored = (await api.GetAsync(WorldDocumentType.Map, id)).Value!;
        Assert.Equal(("village", 3), (restored.Name, restored.Version));
    }

    [Fact]
    public async Task RestoreBackup_OpenMap_TellsEveryoneAndTheyJoinTheRestoredMap()
    {
        var api = await LogInAsync("mira");
        var id = await CreateMapAsync(api);
        var backup = (await api.CreateBackupAsync(new CreateWorldBackupRequest { Name = "empty" })).Value!;
        var tom = Connect(await LogInAsync("tom"));
        await tom.JoinAsync(Request(id));
        await tom.EditAsync(Paint(1, 0));

        Assert.True((await api.RestoreBackupAsync(backup.Id)).Succeeded);

        Assert.Equal("mira", (await NextAsync<LiveEvent.Restored>(tom)).By);
        Assert.Equal(WorldDocumentMessages.NotFound.Key, (await tom.EditAsync(Paint(2, 0))).MessageKey);
        var joined = (await tom.JoinAsync(Request(id))).Value!;
        Assert.Equal(3, joined.Sequence);
        Assert.DoesNotContain("2147483652", joined.Content);
    }

    [Fact]
    public async Task Stop_EditsNotSavedYet_SavesThemFirst()
    {
        using var slow = _factory.WithWebHostBuilder(b => b.UseSetting("LiveEditing:SaveSeconds", "60"));
        var api = await LogInAsync("mira");
        var id = await CreateMapAsync(api);
        var live = slow.Services.GetRequiredService<ILiveWorld>();
        await live.JoinAsync(new LiveUser("c1", api.Account!.Id, "mira"), Request(id));
        await live.EditAsync("c1", Paint(1, 0));
        Assert.Equal(1, (await api.GetAsync(WorldDocumentType.Map, id)).Value!.Version);

        await slow.Services.GetServices<IHostedService>().OfType<LiveSaver>().Single().StopAsync(CancellationToken.None);

        Assert.Equal(2, (await api.GetAsync(WorldDocumentType.Map, id)).Value!.Version);
    }

    [Fact]
    public async Task Disconnect_OnePersonLeaves_TheOthersSeeIt()
    {
        var api = await LogInAsync("mira");
        var id = await CreateMapAsync(api);
        var mira = Connect(api);
        await mira.JoinAsync(Request(id));
        var tom = Connect(await LogInAsync("tom"));
        await tom.JoinAsync(Request(id));
        Assert.Equal(2, (await NextAsync<LiveEvent.PeopleChanged>(mira)).People.Count);

        await tom.StopAsync();

        Assert.Equal("mira", Assert.Single((await NextAsync<LiveEvent.PeopleChanged>(mira)).People).Name);
        Assert.NotNull(await NextAsync<LiveEvent.Disconnected>(tom));
    }
}
