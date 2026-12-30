using System.Net;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Application.World.Live;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Services;
using MythByte.Infrastructure.Persistence;
using MythByte.IntegrationTests.Accounts;
using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.History;
using MythByte.Shared.World.Live;

namespace MythByte.IntegrationTests.World;

public class WorldHistoryControllerTests : IDisposable
{
    private const string Password = "Secret123";
    private const string Map = """{"type":"map","width":4,"height":2,"tilewidth":64,"tileheight":64,"layers":[]}""";

    private readonly AuthApiFactory _factory = new() { PermitLimit = 20 };

    public void Dispose() => _factory.Dispose();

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

    private static async Task<Guid> CreateMapAsync(DeveloperApi api) =>
        (await api.CreateAsync(WorldDocumentType.Map, new CreateWorldDocumentRequest { Name = "town", Content = Map })).Value!.Id;

    private async Task EditAsync(DeveloperApi api, Guid id, params LiveBatch[] batches)
    {
        var live = _factory.Services.GetRequiredService<ILiveWorld>();
        var connection = Guid.NewGuid().ToString();
        await live.JoinAsync(new LiveUser(connection, api.Account!.Id, api.Account.Username), new LiveJoinRequest(WorldDocumentType.Map, id, Guid.NewGuid()));
        foreach (var (index, batch) in batches.Index())
            await live.EditAsync(connection, batch with { Number = index + 1 });
        await live.LeaveAsync(connection);
    }

    private static LiveBatch Paint(string name, int start, int length, int change = 1) => new()
    {
        Tilesets = [new LiveTileset("../Tilesets/grass.tsj", "grass", 8)],
        Tiles = [new LiveTile(0, name.Length, name, 0)],
        TileEdits = [new LiveTileEdit("Ground", [start, length, 0], false, change)]
    };

    private static LiveBatch Sign(LiveObject? value) => new() { ObjectEdits = [new LiveObjectEdit(7, "Objects", value, false, 9)] };

    private static LiveObject SignAt(double x) => new("sign", "Board", x, 0, 64, 64, new Dictionary<string, string> { ["text"] = "Hi" });

    [Theory]
    [InlineData(UserRole.Player, false)]
    [InlineData(UserRole.Moderator, false)]
    [InlineData(UserRole.Developer, true)]
    [InlineData(UserRole.Admin, true)]
    public async Task Endpoints_PerRole_AllowOnlyDevelopersAndAdmins(UserRole role, bool allowed)
    {
        var api = await LogInAsync("mira", role);
        var id = Guid.NewGuid();

        string?[] keys =
        [
            (await api.ListHistoryAsync(WorldDocumentType.Map, id, new WorldHistoryQuery())).MessageKey,
            (await api.GetHistoryAtAsync(WorldDocumentType.Map, id, 0, 0, null)).MessageKey,
            (await api.GetBlameAsync(WorldDocumentType.Map, id)).MessageKey,
            (await api.ListDeletedObjectsAsync(WorldDocumentType.Map, id)).MessageKey,
            (await api.PreviewRevertAsync(WorldDocumentType.Map, id, new WorldRevertRequest { ChangeId = id })).MessageKey
        ];

        Assert.All(keys, k => Assert.Equal(allowed ? WorldDocumentMessages.NotFound.Key : ApiMessages.Forbidden.Key, k));
    }

    [Fact]
    public async Task List_NotLoggedIn_ReturnsUnauthorized()
    {
        var response = await _factory.CreateClient().GetAsync($"/api/world/map/{Guid.NewGuid()}/history");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_EditsOfTwoPeople_CanBeFilteredOnPersonDateLayerAndArea()
    {
        var mira = await LogInAsync("mira");
        var tom = await LogInAsync("tom");
        var id = await CreateMapAsync(mira);
        await EditAsync(mira, id, Paint("path", 0, 6), Paint("path", 6, 1));
        await EditAsync(tom, id, Paint("water", 5, 1), Sign(SignAt(0)), Sign(SignAt(192)));

        async Task<List<WorldChangeSummary>> List(WorldHistoryQuery query) => (await mira.ListHistoryAsync(WorldDocumentType.Map, id, query)).Value!.Changes;

        var all = (await mira.ListHistoryAsync(WorldDocumentType.Map, id, new WorldHistoryQuery())).Value!;
        Assert.Equal(["tom", "tom", "mira", "mira"], all.Changes.Select(c => c.By));
        Assert.Equal(["mira", "tom"], all.People.Select(p => p.Name));
        Assert.Equal([new WorldChangePart("Objects", 1)], all.Changes[0].Parts);
        Assert.Equal([new WorldChangePart("Ground", 7)], all.Changes[2].Parts);
        Assert.Equal(WorldChangeType.Created, all.Changes[3].Type);
        Assert.Equal(DateTimeKind.Utc, all.Changes[0].At.Kind);

        Assert.Equal(2, (await List(new WorldHistoryQuery { UserId = tom.Account!.Id })).Count);
        Assert.Equal(2, (await List(new WorldHistoryQuery { Layer = "Ground" })).Count);
        Assert.Single(await List(new WorldHistoryQuery { Layer = "Objects" }));
        Assert.Equal(["tom", "mira"], (await List(new WorldHistoryQuery { X = 1, Y = 1, Width = 1, Height = 1 })).Select(c => c.By));
        Assert.Equal(["tom", "mira"], (await List(new WorldHistoryQuery { X = 0, Y = 0, Width = 1, Height = 1 })).Select(c => c.By));
        Assert.Empty(await List(new WorldHistoryQuery { To = all.Changes[3].At.AddMinutes(-1) }));
        Assert.Equal(4, (await List(new WorldHistoryQuery { From = all.Changes[3].At.AddMinutes(-1) })).Count);
        Assert.Equal(3, (await List(new WorldHistoryQuery { Skip = 1 })).Count);
    }

    [Fact]
    public async Task Blame_TilesAndObjects_NameTheLastPersonAndTheCreator()
    {
        var mira = await LogInAsync("mira");
        var tom = await LogInAsync("tom");
        var id = await CreateMapAsync(mira);
        await EditAsync(mira, id, Paint("path", 0, 3));
        await EditAsync(tom, id, Paint("water", 1, 1), Sign(SignAt(0)));

        var blame = (await tom.GetBlameAsync(WorldDocumentType.Map, id)).Value!;
        var at = (await tom.GetHistoryAtAsync(WorldDocumentType.Map, id, 1, 0, 7)).Value!;

        Assert.Equal([0, 0, 1, 0, 1, 0, 1, 1, 2, 0, 1, 0], blame.Runs);
        Assert.Equal((0, 1), (blame.Creator, blame.Objects[7]));
        Assert.Equal([(null, "sign 'Board' at 0, 0"), ("path", "water"), (null, "path"), (null, null)], at.Select(c => (c.Before, c.After)));
    }

    [Fact]
    public async Task PreviewRevert_PersonAndDeletedObject_ReturnsTheEditsWithoutChangingTheMap()
    {
        var mira = await LogInAsync("mira");
        var tom = await LogInAsync("tom");
        var id = await CreateMapAsync(mira);
        await EditAsync(mira, id, Paint("path", 0, 6), Sign(SignAt(64)));
        await EditAsync(tom, id, Paint("water", 4, 4), Sign(null));
        var version = (await mira.GetAsync(WorldDocumentType.Map, id)).Value!.Version;

        var byTom = (await mira.PreviewRevertAsync(WorldDocumentType.Map, id, new WorldRevertRequest { UserId = tom.Account!.Id, Layer = "Ground" })).Value!;
        var byMira = (await mira.PreviewRevertAsync(WorldDocumentType.Map, id, new WorldRevertRequest { UserId = mira.Account!.Id })).Value!;
        var deleted = Assert.Single((await mira.ListDeletedObjectsAsync(WorldDocumentType.Map, id)).Value!);
        var restored = (await mira.PreviewRevertAsync(WorldDocumentType.Map, id, new WorldRevertRequest { ChangeId = deleted.ChangeId, ObjectId = deleted.ObjectId })).Value!;

        Assert.Equal([4, 2, 0, 6, 2, LiveTileEdit.Empty], Assert.Single(byTom.Edits.TileEdits).Runs);
        Assert.Equal("path", Assert.Single(byTom.Edits.Tiles).Name);
        Assert.Equal([0, 4, LiveTileEdit.Empty], Assert.Single(byMira.Edits.TileEdits).Runs);
        Assert.Equal((2, "tom"), (byMira.Newer, Assert.Single(byMira.NewerBy)));
        Assert.Equal((64d, "Hi"), (Assert.Single(restored.Edits.ObjectEdits).Object!.X, restored.Edits.ObjectEdits[0].Object!.Properties["text"]));
        Assert.Equal(version, (await mira.GetAsync(WorldDocumentType.Map, id)).Value!.Version);
    }

    [Fact]
    public async Task At_ManyClicksInARow_AreNotRateLimited()
    {
        var api = await LogInAsync("mira");
        var id = await CreateMapAsync(api);

        for (var i = 0; i < 30; i++)
            Assert.True((await api.GetHistoryAtAsync(WorldDocumentType.Map, id, 0, 0, null)).Succeeded);
    }

    [Fact]
    public async Task PreviewRevert_WithoutAnyLimit_IsRefused()
    {
        var api = await LogInAsync("mira");
        var id = await CreateMapAsync(api);

        var response = await api.PreviewRevertAsync(WorldDocumentType.Map, id, new WorldRevertRequest());

        Assert.Equal(WorldDocumentMessages.RevertTooWide.Key, response.MessageKey);
    }
}
