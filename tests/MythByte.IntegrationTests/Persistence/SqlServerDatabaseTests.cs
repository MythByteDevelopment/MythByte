using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Infrastructure;
using MythByte.Infrastructure.Persistence;

namespace MythByte.IntegrationTests.Persistence;

public class SqlServerDatabaseTests : IAsyncLifetime
{
    private readonly string _connectionString = BuildConnectionString();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(SqlServerFactAttribute.ConnectionStringVariable)))
            return;

        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<MythByteDbContext>().Database.EnsureDeletedAsync();
    }

    [SqlServerFact]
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

    [SqlServerFact]
    public async Task MigrateDatabase_DatabaseMissing_SyncsSkillsFromContent()
    {
        using var provider = BuildProvider();

        provider.MigrateDatabase();
        provider.MigrateDatabase();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();

        Assert.Equal(["attack", "block", "heal", "slow"], await context.Skills.OrderBy(s => s.Key).Select(s => s.Key).ToListAsync());
    }

    [SqlServerFact]
    public async Task MigrateDatabase_RunTwice_KeepsOneHistoryRowPerMigration()
    {
        using var provider = BuildProvider();

        provider.MigrateDatabase();
        provider.MigrateDatabase();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();

        Assert.Equal(context.Database.GetMigrations().Count(), await CountHistoryRowsAsync(context));
    }

    [SqlServerFact]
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
        return context.Database.SqlQueryRaw<int>($"SELECT COUNT(*) AS [Value] FROM [{Dependencies.MigrationsHistoryTable}]").SingleAsync();
    }

    private static string BuildConnectionString()
    {
        var server = Environment.GetEnvironmentVariable(SqlServerFactAttribute.ConnectionStringVariable);

        if (string.IsNullOrWhiteSpace(server))
            return string.Empty;

        return new SqlConnectionStringBuilder(server)
        {
            InitialCatalog = $"MythByteTest_{Guid.NewGuid():N}"
        }.ConnectionString;
    }
}
