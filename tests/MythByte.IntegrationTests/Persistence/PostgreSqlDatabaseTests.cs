using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Application.World.Backups;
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
    public async Task WorldBackups_RestoreInATransaction_SwapsNamesAndRollsBackOnAConflict()
    {
        using var provider = BuildProvider();
        provider.MigrateDatabase();
        using var scope = provider.CreateScope();
        var documents = scope.ServiceProvider.GetRequiredService<IWorldDocumentRepository>();
        var backups = scope.ServiceProvider.GetRequiredService<IWorldBackupRepository>();
        await documents.AddAsync(new WorldDocument { Name = "town", Content = new string('x', 1_000_000) });
        await documents.AddAsync(new WorldDocument { Name = "cave", Content = "{}" });
        var backup = new WorldBackup { Reason = WorldBackupReason.Named, Name = "first" };
        await backups.TakeAsync(backup);

        var swapped = await backups.TryInTransactionAsync(async () =>
        {
            var all = await documents.GetAllWithDeletedAsync();
            var restore = WorldRestore.Everything(all, all.Select(d => new WorldBackupDocument { DocumentId = d.Id, Name = d.Name == "town" ? "cave" : "town", Content = d.Content }).ToList(), Guid.NewGuid(), DateTime.UtcNow);
            restore.UseTemporaryNames();
            await documents.SaveAsync();
            restore.UseNewNames();
            await documents.SaveAsync();
        });
        var refused = await backups.TryInTransactionAsync(async () =>
        {
            await backups.TakeAsync(new WorldBackup { Reason = WorldBackupReason.BeforeRestore });
            foreach (var document in await documents.GetAllWithDeletedAsync())
                document.Name = "same";
            await documents.SaveAsync();
        });

        Assert.True(swapped);
        Assert.False(refused);
        Assert.Equal(1_000_000, (await backups.GetWithContentAsync(backup.Id))!.Documents.Single(d => d.Name == "town").Content.Length);
        Assert.Equal("first", Assert.Single(await backups.ListAsync()).Name);
        Assert.True(await backups.HasChangesSinceNewestAsync());
        Assert.True(await backups.DeleteAsync(backup.Id));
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
