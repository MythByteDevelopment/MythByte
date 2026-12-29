using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Services;
using MythByte.Infrastructure.Persistence;
using MythByte.IntegrationTests.Accounts;
using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Responses;
using MythByte.Shared.World;

namespace MythByte.IntegrationTests.World;

public class WorldDocumentsControllerTests : IDisposable
{
    private const string Password = "Secret123";
    private const string Map = """{"type":"map","width":2,"height":2,"layers":[]}""";
    private const string OtherMap = """{"type":"map","width":3,"height":3,"layers":[]}""";

    private readonly AuthApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<DeveloperApi> LogInAsync(string username, UserRole role)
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

    private static Task<ApiResponse<WorldDocumentSummary>> CreateAsync(DeveloperApi api, string name = "town", WorldDocumentType type = WorldDocumentType.Map) =>
        api.CreateAsync(type, new CreateWorldDocumentRequest { Name = name, Content = Map });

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
            (await api.ListAsync(WorldDocumentType.Map)).MessageKey,
            (await api.GetAsync(WorldDocumentType.Map, id)).MessageKey,
            (await CreateAsync(api)).MessageKey,
            (await api.SaveAsync(WorldDocumentType.Map, id, new SaveWorldDocumentRequest { Content = Map })).MessageKey,
            (await api.RenameAsync(WorldDocumentType.Map, id, new RenameWorldDocumentRequest { Name = "x" })).MessageKey,
            (await api.DeleteAsync(WorldDocumentType.Map, id)).MessageKey,
            (await api.RestoreAsync(WorldDocumentType.Map, id)).MessageKey
        ];

        if (allowed)
            Assert.DoesNotContain(ApiMessages.Forbidden.Key, keys);
        else
            Assert.All(keys, k => Assert.Equal(ApiMessages.Forbidden.Key, k));
    }

    [Fact]
    public async Task List_NotLoggedIn_ReturnsUnauthorized()
    {
        var response = await _factory.CreateClient().GetAsync("/api/world/map");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/world/castle")]
    [InlineData("/api/world/9")]
    public async Task List_UnknownType_ReturnsBadRequest(string path)
    {
        await LogInAsync("mira", UserRole.Developer);
        using var client = _factory.CreateClient();
        var login = await new ApiSender(client).SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", null, new LoginRequest { Login = "mira", Password = Password });

        var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, path) { Headers = { Authorization = new("Bearer", login.Value!.Token) } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateSaveAndGet_Map_KeepsContentVersionAndEditor()
    {
        var mira = await LogInAsync("mira", UserRole.Developer);
        var tom = await LogInAsync("tom", UserRole.Developer);

        var created = (await CreateAsync(mira)).Value!;
        var saved = (await tom.SaveAsync(WorldDocumentType.Map, created.Id, new SaveWorldDocumentRequest { Version = created.Version, Content = OtherMap })).Value!;
        var loaded = (await mira.GetAsync(WorldDocumentType.Map, created.Id)).Value!;

        Assert.Equal((1, "mira"), (created.Version, created.UpdatedBy));
        Assert.Equal((2, "tom"), (saved.Version, saved.UpdatedBy));
        Assert.Equal((2, "tom", OtherMap), (loaded.Version, loaded.UpdatedBy, loaded.Content));
    }

    [Fact]
    public async Task Save_OldVersion_ReturnsConflictAndKeepsTheNewestContent()
    {
        var mira = await LogInAsync("mira", UserRole.Developer);
        var tom = await LogInAsync("tom", UserRole.Developer);
        var created = (await CreateAsync(mira)).Value!;
        await tom.SaveAsync(WorldDocumentType.Map, created.Id, new SaveWorldDocumentRequest { Version = 1, Content = OtherMap });

        var conflict = await mira.SaveAsync(WorldDocumentType.Map, created.Id, new SaveWorldDocumentRequest { Version = 1, Content = Map });

        Assert.Equal(WorldDocumentMessages.ConflictKey, conflict.MessageKey);
        Assert.Equal("tom saved 'town' after you opened it.", conflict.Message);
        Assert.Equal(OtherMap, (await mira.GetAsync(WorldDocumentType.Map, created.Id)).Value!.Content);
    }

    [Fact]
    public async Task Rename_OpenElsewhere_LetsTheOtherSaveWithoutConflict()
    {
        var mira = await LogInAsync("mira", UserRole.Developer);
        var created = (await CreateAsync(mira)).Value!;

        await mira.RenameAsync(WorldDocumentType.Map, created.Id, new RenameWorldDocumentRequest { Name = "caves/mine" });
        var saved = await mira.SaveAsync(WorldDocumentType.Map, created.Id, new SaveWorldDocumentRequest { Version = 1, Content = OtherMap });

        Assert.Equal(("caves/mine", 2), (saved.Value!.Name, saved.Value.Version));
    }

    [Fact]
    public async Task DeleteAndRestore_Map_MovesBetweenListsAndKeepsContent()
    {
        var mira = await LogInAsync("mira", UserRole.Developer);
        var created = (await CreateAsync(mira)).Value!;

        await mira.DeleteAsync(WorldDocumentType.Map, created.Id);
        Assert.Empty((await mira.ListAsync(WorldDocumentType.Map)).Value!);
        Assert.Equal("town", Assert.Single((await mira.ListAsync(WorldDocumentType.Map, true)).Value!).Name);
        Assert.Equal(WorldDocumentMessages.NotFound.Key, (await mira.SaveAsync(WorldDocumentType.Map, created.Id, new SaveWorldDocumentRequest { Version = 1, Content = Map })).MessageKey);
        Assert.Equal("world_document.name_deleted", (await CreateAsync(mira)).MessageKey);

        await mira.RestoreAsync(WorldDocumentType.Map, created.Id);
        Assert.Equal(Map, (await mira.GetAsync(WorldDocumentType.Map, created.Id)).Value!.Content);
    }

    [Fact]
    public async Task Create_SameNameOtherType_IsAllowed()
    {
        var mira = await LogInAsync("mira", UserRole.Developer);
        await CreateAsync(mira);

        var quest = await CreateAsync(mira, type: WorldDocumentType.Quest);
        var again = await CreateAsync(mira);

        Assert.True(quest.Succeeded);
        Assert.Equal("world_document.name_taken", again.MessageKey);
        Assert.Single((await mira.ListAsync(WorldDocumentType.Quest)).Value!);
    }

    [Fact]
    public async Task TrySaveAsync_TwoContextsWithTheSameVersion_SecondFails()
    {
        var mira = await LogInAsync("mira", UserRole.Developer);
        var id = (await CreateAsync(mira)).Value!.Id;
        using var first = _factory.Services.CreateScope();
        using var second = _factory.Services.CreateScope();
        var one = first.ServiceProvider.GetRequiredService<Domain.Repositories.IWorldDocumentRepository>();
        var two = second.ServiceProvider.GetRequiredService<Domain.Repositories.IWorldDocumentRepository>();
        (await one.FindAsync(WorldDocumentKind.Map, id))!.Version++;
        (await two.FindAsync(WorldDocumentKind.Map, id))!.Version++;

        Assert.True(await one.TrySaveAsync());
        Assert.False(await two.TrySaveAsync());
    }

    [Theory]
    [InlineData(UserRole.Admin, true)]
    [InlineData(UserRole.Developer, false)]
    public async Task SetRole_PerRole_OnlyAdminsCanMakeDevelopers(UserRole role, bool allowed)
    {
        await LogInAsync("tom", UserRole.Player);
        var api = await LogInAsync("mira", role);

        var response = await api.SetRoleAsync("tom", AccountRole.Developer);
        using var scope = _factory.Services.CreateScope();
        var tom = await scope.ServiceProvider.GetRequiredService<MythByteDbContext>().Users.SingleAsync(u => u.Username == "tom");

        Assert.Equal(allowed, response.Succeeded);
        Assert.Equal(allowed ? UserRole.Developer : UserRole.Player, tom.Role);
    }
}
