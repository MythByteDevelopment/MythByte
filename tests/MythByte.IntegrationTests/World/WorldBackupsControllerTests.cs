using System.IO.Compression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using MythByte.API.Live;
using MythByte.Application.World.Live;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Services;
using MythByte.Infrastructure.Persistence;
using MythByte.IntegrationTests.Accounts;
using MythByte.IntegrationTests.Persistence;
using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.Backups;
using MythByte.Shared.World.Live;

namespace MythByte.IntegrationTests.World;

public class WorldBackupsControllerTests : IDisposable
{
    private const string Password = "Secret123";
    private const string Map = """{"type":"map","width":2,"height":2,"layers":[]}""";

    private readonly AuthApiFactory _factory = new();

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

    private static async Task<Guid> CreateMapAsync(DeveloperApi api, string name) =>
        (await api.CreateAsync(WorldDocumentType.Map, new CreateWorldDocumentRequest { Name = name, Content = Map })).Value!.Id;

    private static async Task<WorldBackupSummary> BackUpAsync(DeveloperApi api, string name = "before the castle") =>
        (await api.CreateBackupAsync(new CreateWorldBackupRequest { Name = name })).Value!;

    private static async Task<string[]> NamesAsync(DeveloperApi api, bool deleted = false) =>
        (await api.ListAsync(WorldDocumentType.Map, deleted)).Value!.Select(m => m.Name).ToArray();

    private async Task EditAsync(DeveloperApi api, Guid id, int x = 1)
    {
        var live = _factory.Services.GetRequiredService<ILiveWorld>();
        var connection = Guid.NewGuid().ToString();
        await live.JoinAsync(new LiveUser(connection, api.Account!.Id, api.Account.Username), new LiveJoinRequest(WorldDocumentType.Map, id, Guid.NewGuid()));
        await live.EditAsync(connection, new LiveBatch { Number = 1, PropertyEdits = [new LivePropertyEdit("spawnX", x.ToString(), false)] });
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

        string?[] keys =
        [
            (await api.ListBackupsAsync()).MessageKey,
            (await api.GetBackupAsync(id)).MessageKey,
            (await api.GetBackupDocumentAsync(id, id)).MessageKey,
            (await api.DownloadBackupAsync(id)).MessageKey,
            (await api.CreateBackupAsync(new CreateWorldBackupRequest { Name = "x" })).MessageKey,
            (await api.RestoreBackupAsync(id)).MessageKey,
            (await api.RestoreBackupDocumentAsync(id, id)).MessageKey,
            (await api.DeleteBackupAsync(id)).MessageKey
        ];

        string?[] expected = allowed
            ? [null, .. Enumerable.Repeat(WorldBackupMessages.NotFound.Key, 3), null, .. Enumerable.Repeat(WorldBackupMessages.NotFound.Key, 3)]
            : [.. Enumerable.Repeat(ApiMessages.Forbidden.Key, 8)];
        Assert.Equal(expected, keys);
    }

    [Fact]
    public async Task Create_MapStillOpen_ContainsTheLatestEdits()
    {
        var mira = await LogInAsync("mira");
        var id = await CreateMapAsync(mira, "town");
        await EditAsync(mira, id);

        var created = await BackUpAsync(mira);
        var listed = Assert.Single((await mira.ListBackupsAsync()).Value!);
        var opened = (await mira.GetBackupAsync(created.Id)).Value!;
        var document = (await mira.GetBackupDocumentAsync(created.Id, id)).Value!;

        Assert.Equal((WorldBackupType.Named, "before the castle", "mira", 1), (listed.Reason, listed.Name, listed.CreatedBy, listed.DocumentCount));
        Assert.Equal(("town", 2), (Assert.Single(opened.Documents).Name, opened.Documents[0].Version));
        Assert.Contains("spawnX", document.Content);
    }

    [Fact]
    public async Task Create_NoName_IsRefused()
    {
        var response = await (await LogInAsync("mira")).CreateBackupAsync(new CreateWorldBackupRequest { Name = " " });

        Assert.Equal(WorldBackupMessages.NameInvalid.Key, response.MessageKey);
    }

    [Fact]
    public async Task Restore_Everything_PutsMapsNamesAndDeletionsBack()
    {
        var mira = await LogInAsync("mira");
        var town = await CreateMapAsync(mira, "town");
        var cave = await CreateMapAsync(mira, "cave");
        var backup = await BackUpAsync(mira);
        await EditAsync(mira, town);
        await mira.RenameAsync(WorldDocumentType.Map, town, new RenameWorldDocumentRequest { Name = "village" });
        await mira.DeleteAsync(WorldDocumentType.Map, cave);
        await CreateMapAsync(mira, "town");

        var response = await mira.RestoreBackupAsync(backup.Id);

        Assert.True(response.Succeeded, response.Message);
        Assert.Equal(["cave", "town"], await NamesAsync(mira));
        Assert.Equal(["town_2"], await NamesAsync(mira, true));
        Assert.Equal(Map, (await mira.GetAsync(WorldDocumentType.Map, town)).Value!.Content);
    }

    [Fact]
    public async Task Restore_Everything_KeepsTheWorkFromBeforeAsABackup()
    {
        var mira = await LogInAsync("mira");
        var town = await CreateMapAsync(mira, "town");
        var backup = await BackUpAsync(mira);
        await EditAsync(mira, town);

        await mira.RestoreBackupAsync(backup.Id);
        var before = (await mira.ListBackupsAsync()).Value!.Single(b => b.Reason == WorldBackupType.BeforeRestore);
        await mira.RestoreBackupAsync(before.Id);

        Assert.Equal("mira", before.CreatedBy);
        Assert.Contains("spawnX", (await mira.GetAsync(WorldDocumentType.Map, town)).Value!.Content);
        Assert.Equal(3, (await mira.ListBackupsAsync()).Value!.Count);
    }

    [Fact]
    public async Task RestoreDocument_OneMap_LeavesTheOthersAlone()
    {
        var mira = await LogInAsync("mira");
        var town = await CreateMapAsync(mira, "town");
        var cave = await CreateMapAsync(mira, "cave");
        var backup = await BackUpAsync(mira);
        await EditAsync(mira, town);
        await EditAsync(mira, cave);
        await mira.DeleteAsync(WorldDocumentType.Map, town);

        var restored = (await mira.RestoreBackupDocumentAsync(backup.Id, town)).Value!;

        Assert.Equal(("town", 3), (restored.Name, restored.Version));
        Assert.Equal(Map, (await mira.GetAsync(WorldDocumentType.Map, town)).Value!.Content);
        Assert.Contains("spawnX", (await mira.GetAsync(WorldDocumentType.Map, cave)).Value!.Content);
    }

    [Fact]
    public async Task Download_Backup_IsAZipWithTheMaps()
    {
        var mira = await LogInAsync("mira");
        await CreateMapAsync(mira, "town");
        await CreateMapAsync(mira, "caves/mine");
        var backup = await BackUpAsync(mira);

        using var archive = new ZipArchive(new MemoryStream((await mira.DownloadBackupAsync(backup.Id)).Value!));

        Assert.Equal(["Maps/caves/mine.tmj", "Maps/town.tmj"], archive.Entries.Select(e => e.FullName));
    }

    [Fact]
    public async Task Delete_Backup_RemovesItAndItsContentForGood()
    {
        var mira = await LogInAsync("mira");
        await CreateMapAsync(mira, "town");
        var backup = await BackUpAsync(mira);

        await mira.DeleteBackupAsync(backup.Id);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();
        Assert.False(await context.WorldBackups.IgnoreQueryFilters().AnyAsync());
        Assert.False(await context.WorldBackupDocuments.IgnoreQueryFilters().AnyAsync());
        Assert.Equal(["town"], await NamesAsync(mira));
    }

    [Fact]
    public async Task DailyBackups_SeveralDays_MakesOneADayWhenSomethingChangedAndDeletesOldOnes()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));
        using var app = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(time);
        }));
        var daily = app.Services.GetServices<IHostedService>().OfType<DailyBackups>().Single();
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();
        var document = new WorldDocument { Name = "town", Content = Map };

        async Task<int> CountAfterCheckAsync(double days, bool edit = false)
        {
            time.Now += TimeSpan.FromDays(days);
            if (edit)
                document.Version++;
            await context.SaveChangesAsync();
            await daily.CheckAsync();
            return await context.WorldBackups.CountAsync();
        }

        Assert.Equal(0, await CountAfterCheckAsync(0));
        context.WorldDocuments.Add(document);
        Assert.Equal(0, await CountAfterCheckAsync(0.1));
        Assert.Equal(1, await CountAfterCheckAsync(1));
        Assert.Equal(1, await CountAfterCheckAsync(0.1, edit: true));
        Assert.Equal(2, await CountAfterCheckAsync(1));
        Assert.Equal(2, await CountAfterCheckAsync(1));
        context.WorldBackups.Add(new WorldBackup { Reason = WorldBackupReason.Named, Name = "keep me" });
        Assert.Equal(3, await CountAfterCheckAsync(0.1));
        Assert.Equal(2, await CountAfterCheckAsync(40));

        var left = await context.WorldBackups.OrderBy(b => b.CreatedAt).Select(b => b.Reason).ToListAsync();
        Assert.Equal([WorldBackupReason.Named, WorldBackupReason.Daily], left);
    }

    [Fact]
    public async Task DailyBackups_RestartedTheSameDay_DoesNotMakeASecondOne()
    {
        var mira = await LogInAsync("mira");
        var id = await CreateMapAsync(mira, "town");
        await Restarted().CheckAsync();
        await EditAsync(mira, id);

        await Restarted().CheckAsync();

        Assert.Single((await mira.ListBackupsAsync()).Value!);

        DailyBackups Restarted() => ActivatorUtilities.CreateInstance<DailyBackups>(_factory.Services);
    }
}
