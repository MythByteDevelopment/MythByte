using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure;
using MythByte.Infrastructure.Persistence;
using Npgsql;

namespace MythByte.IntegrationTests.Persistence;

public class PostgreSqlDatabaseTests : IAsyncLifetime
{
    private readonly string _connectionString = BuildConnectionString();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(PostgreSqlFactAttribute.ConnectionStringVariable)))
            return;

        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<MythByteDbContext>().Database.EnsureDeletedAsync();
    }

    [PostgreSqlFact]
    public async Task MigrateDatabase_DatabaseMissing_CreatesDatabaseWithAllMigrations()
    {
        using var provider = BuildProvider();

        provider.MigrateDatabase();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();

        Assert.True(await context.Database.CanConnectAsync());
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.Equal(context.Database.GetMigrations(), await context.Database.GetAppliedMigrationsAsync());
        Assert.Equal(context.Database.GetMigrations().Count(), await CountHistoryRowsAsync(context));
    }

    [PostgreSqlFact]
    public async Task MigrateDatabase_DatabaseMissing_SyncsSkillsFromContent()
    {
        using var provider = BuildProvider();

        provider.MigrateDatabase();
        provider.MigrateDatabase();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();

        Assert.Equal(["attack", "block", "heal", "slow"], await context.Skills.OrderBy(s => s.Key).Select(s => s.Key).ToListAsync());
    }

    [PostgreSqlFact]
    public async Task MigrateDatabase_RunTwice_KeepsOneHistoryRowPerMigration()
    {
        using var provider = BuildProvider();

        provider.MigrateDatabase();
        provider.MigrateDatabase();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();

        Assert.Equal(context.Database.GetMigrations().Count(), await CountHistoryRowsAsync(context));
    }

    [PostgreSqlFact]
    public async Task DiscordOutbox_SavedMessage_IsDueUntilSent()
    {
        using var provider = BuildProvider();
        provider.MigrateDatabase();
        using var scope = provider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IDiscordOutboxRepository>();
        var message = new DiscordOutboxMessage
        {
            Type = DiscordMessageType.RareSpawn,
            ChannelKey = "RareSpawn",
            Title = "Rare companion",
            Text = "A Mossling appeared.",
            Fields = [new DiscordOutboxField { Name = "Region", Value = "Forest" }],
            ForumTags = ["Open"]
        };

        await repository.AddAsync(message);
        var due = await repository.GetDueIdsAsync("RareSpawn", DateTime.UtcNow, 10);
        var keys = await repository.GetDueChannelKeysAsync(DateTime.UtcNow);
        message.Status = DiscordOutboxStatus.Sent;
        await repository.SaveAsync();
        var dueAfterSending = await repository.GetDueIdsAsync("RareSpawn", DateTime.UtcNow, 10);

        Assert.Equal([message.Id], due);
        Assert.Equal(["RareSpawn"], keys);
        Assert.Empty(dueAfterSending);
    }

    [PostgreSqlFact]
    public async Task WorldDocuments_SavedTwiceWithTheSameVersion_SecondFails()
    {
        using var provider = BuildProvider();
        provider.MigrateDatabase();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();
        var one = first.ServiceProvider.GetRequiredService<IWorldDocumentRepository>();
        var two = second.ServiceProvider.GetRequiredService<IWorldDocumentRepository>();
        var document = new WorldDocument { Kind = WorldDocumentKind.Map, Name = "town", Content = new string('x', 1_000_000) };
        await one.AddAsync(document);
        var other = (await two.FindAsync(WorldDocumentKind.Map, document.Id))!;

        document.Version++;
        other.Version++;

        Assert.True(await one.TrySaveAsync());
        Assert.False(await two.TrySaveAsync());
        Assert.Equal(["town"], (await two.ListAsync(WorldDocumentKind.Map, false)).Select(d => d.Name));
    }

    [PostgreSqlFact]
    public async Task WorldHistory_EveryQuery_WorksOnPostgreSql()
    {
        using var provider = BuildProvider();
        provider.MigrateDatabase();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();
        var history = scope.ServiceProvider.GetRequiredService<IWorldHistoryRepository>();
        var user = await context.Users.FirstAsync();
        var document = new WorldDocument { Id = Guid.NewGuid(), Kind = WorldDocumentKind.Map, Name = "town", Content = "{}" };
        WorldChange Change(int sequence, WorldChangeKind kind) => new() { Id = Guid.NewGuid(), DocumentId = document.Id, UserId = user.Id, Kind = kind, Sequence = sequence, CreatedAt = new DateTime(2026, 1, sequence, 0, 0, 0, DateTimeKind.Utc) };
        var created = Change(1, WorldChangeKind.Created);
        var painted = Change(2, WorldChangeKind.Edited);
        var deleted = Change(3, WorldChangeKind.Edited);
        context.WorldDocuments.Add(document);
        history.Add([created, painted, deleted],
        [
            new WorldEdit { ChangeId = painted.Id, DocumentId = document.Id, Sequence = 2, Kind = WorldEditKind.Tile, Name = "Ground", X = 2, Y = 1, Length = 3 },
            new WorldEdit { ChangeId = painted.Id, DocumentId = document.Id, Sequence = 2, Kind = WorldEditKind.Object, Name = "Objects", Number = 7, X = 4, Y = 4, Length = 1, After = "{}" },
            new WorldEdit { ChangeId = deleted.Id, DocumentId = document.Id, Sequence = 3, Kind = WorldEditKind.Object, Name = "Objects", Number = 7, X = 4, Y = 4, Length = 1, FromX = 4, FromY = 4, Before = "{}" }
        ]);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var filter = new WorldHistoryFilter { UserId = user.Id, From = painted.CreatedAt, To = deleted.CreatedAt, Kind = WorldEditKind.Tile, Layer = "Ground", Area = new WorldArea(4, 0, 1, 2) };

        Assert.Equal([deleted.Id, painted.Id, created.Id], (await history.ListAsync(document.Id, new WorldHistoryFilter(), 0, 10)).Select(c => c.Id));
        Assert.Equal([painted.Id], (await history.ListAsync(document.Id, filter, 0, 10)).Select(c => c.Id));
        Assert.Equal([3, 1], (await history.CountAsync([painted.Id])).Select(c => c.Count));
        Assert.Equal(user.Username, Assert.Single(await history.PeopleAsync(document.Id)).Name);
        Assert.Equal(created.Id, (await history.GetCreatedAsync(document.Id))!.Id);
        Assert.Equal(3, (await history.AtAsync(document.Id, 4, 1, 7, 10)).Count);
        Assert.Equal(3, (await history.FromFirstMatchAsync(document.Id, filter)).Count);
        Assert.Equal([1, 1, 3], (await history.NewestFirstAsync(document.Id)).Select(e => e.Length).Order());
        Assert.Equal(deleted.Id, Assert.Single(await history.DeletedObjectsAsync(document.Id, 10)).Change.Id);
    }

    [PostgreSqlFact]
    public async Task AddWorldHistory_MapThatWasNeverEdited_BelongsToWhoMadeIt()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync("InitialCreate");
        var user = new User { Username = "Mira", Email = "mira@site.example", HashedPassword = "hashed" };
        context.Users.Add(user);
        context.WorldDocuments.Add(new WorldDocument { Kind = WorldDocumentKind.Map, Name = "imported", Content = "{}", EditorId = user.Id });
        context.WorldDocuments.Add(new WorldDocument { Kind = WorldDocumentKind.Map, Name = "edited", Content = "{}", EditorId = user.Id, Version = 2 });
        await context.SaveChangesAsync();

        await migrator.MigrateAsync();

        var change = await context.WorldChanges.SingleAsync();
        Assert.Equal(("imported", user.Id, WorldChangeKind.Created), ((await context.WorldDocuments.SingleAsync(d => d.Id == change.DocumentId)).Name, change.UserId, change.Kind));
    }

    [PostgreSqlFact]
    public async Task Users_NamesDifferOnlyInCase_SecondIsRejected()
    {
        using var provider = BuildProvider();
        provider.MigrateDatabase();

        await AddUserAsync(provider, "Mira", "mira@site.example");

        await Assert.ThrowsAsync<DbUpdateException>(() => AddUserAsync(provider, "MIRA", "other@site.example"));
        await Assert.ThrowsAsync<DbUpdateException>(() => AddUserAsync(provider, "Other", "Mira@Site.example"));
    }

    [PostgreSqlFact]
    public async Task Users_RegisteredAtTheSameTime_OnlyOneIsStored()
    {
        using var provider = BuildProvider();
        provider.MigrateDatabase();
        string[] usernames = ["mira", "Mira", "MIRA", "mIrA"];

        var results = await Task.WhenAll(usernames.Select((username, i) => TryAddUserAsync(provider, username, $"mira{i}@site.example")));

        Assert.Equal(1, results.Count(added => added));
    }

    [PostgreSqlFact]
    public async Task Users_LookupInOtherCase_FindsUser()
    {
        using var provider = BuildProvider();
        provider.MigrateDatabase();
        await AddUserAsync(provider, "Mira", "Mira@Site.example");
        using var scope = provider.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var byUsername = await users.GetByUsernameAsync("mIRA");
        var byEmail = await users.GetByEmailAsync("MIRA@SITE.EXAMPLE");

        Assert.Equal("Mira", byUsername?.Username);
        Assert.Equal("Mira", byEmail?.Username);
    }

    [PostgreSqlFact]
    public async Task Dates_LocalAndUtc_AreStoredAndReadAsUtc()
    {
        using var provider = BuildProvider();
        provider.MigrateDatabase();
        var utc = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();
        var message = new DiscordOutboxMessage
        {
            ChannelKey = "Release",
            Title = "Release",
            Text = "Release",
            NextAttemptAt = utc.ToLocalTime(),
            SentAt = utc
        };
        context.DiscordOutbox.Add(message);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var stored = await context.DiscordOutbox.SingleAsync(m => m.NextAttemptAt == utc.ToLocalTime());
        var columnTypes = await context.Database
            .SqlQueryRaw<string>("SELECT DISTINCT data_type::text AS \"Value\" FROM information_schema.columns WHERE table_schema = 'public' AND column_name LIKE '%At'")
            .ToListAsync();

        Assert.Equal((utc, utc), (stored.NextAttemptAt, stored.SentAt));
        Assert.Equal((DateTimeKind.Utc, DateTimeKind.Utc), (stored.NextAttemptAt!.Value.Kind, stored.CreatedAt.Kind));
        Assert.Equal(["timestamp with time zone"], columnTypes);
    }

    [PostgreSqlFact]
    public async Task ApiStartup_DatabaseMissing_CreatesDatabaseAndServesRequests()
    {
        using var factory = new MythByteApiFactory().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:ConnectionString", _connectionString);
            builder.UseSetting("Database:MigrateOnStartup", "true");
        });
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/system/version");
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
    }

    private static async Task AddUserAsync(ServiceProvider provider, string username, string email)
    {
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IUserRepository>().AddAsync(new User { Username = username, Email = email, HashedPassword = "hashed" });
    }

    private static async Task<bool> TryAddUserAsync(ServiceProvider provider, string username, string email)
    {
        try
        {
            await AddUserAsync(provider, username, email);

            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    private ServiceProvider BuildProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = _connectionString,
                ["Database:SeedDemoData"] = "true"
            })
            .Build();

        var services = new ServiceCollection();
        services.RegisterInfrastructure(configuration);

        return services.BuildServiceProvider();
    }

    private static Task<int> CountHistoryRowsAsync(MythByteDbContext context)
    {
        return context.Database.SqlQueryRaw<int>($"SELECT COUNT(*)::int AS \"Value\" FROM \"{Dependencies.MigrationsHistoryTable}\"").SingleAsync();
    }

    private static string BuildConnectionString()
    {
        var server = Environment.GetEnvironmentVariable(PostgreSqlFactAttribute.ConnectionStringVariable);

        if (string.IsNullOrWhiteSpace(server))
            return string.Empty;

        return new NpgsqlConnectionStringBuilder(server)
        {
            Database = $"mythbyte_test_{Guid.NewGuid():N}"
        }.ConnectionString;
    }
}
