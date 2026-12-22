using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MythByte.API;
using MythByte.API.Options;
using MythByte.Application;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure;
using MythByte.Infrastructure.ContentLoading;
using MythByte.Infrastructure.Options;
using MythByte.Infrastructure.Persistence;
using MythByte.Infrastructure.Repositories;
using MythByte.IntegrationTests.Persistence;
using MythByte.Networking;

namespace MythByte.IntegrationTests;

public class DependenciesTests
{
    private const string ConnectionString = "Server=localhost;Database=MythByteTests;Trusted_Connection=True;TrustServerCertificate=True";

    [Fact]
    public void RegisterLayers_AllEntryPoints_BuildServiceProvider()
    {
        var services = new ServiceCollection();

        services
            .RegisterApplication()
            .RegisterInfrastructure(Configuration())
            .RegisterNetworking();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        Assert.NotNull(provider);
    }

    [Fact]
    public void RegisterAPI_ShortJwtKey_FailsValidation()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "too-short",
                ["Jwt:Issuer"] = "MythByte",
                ["Jwt:ExpiryMinutes"] = "60"
            })
            .Build();
        services.RegisterAPI(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<JwtOptions>>().Value);
    }

    [Fact]
    public void RegisterInfrastructure_DbContext_UsesSqlServerWithMigrationsTableAndRetries()
    {
        using var provider = BuildProvider(Configuration());
        using var scope = provider.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();
        var relational = RelationalOptionsExtension.Extract(context.GetService<IDbContextOptions>());

        Assert.True(context.Database.IsSqlServer());
        Assert.Equal("Migrations", relational.MigrationsHistoryTableName);
        Assert.True(context.Database.CreateExecutionStrategy().RetriesOnFailure);
    }

    [Fact]
    public void RegisterInfrastructure_SeedDemoDataOn_RegistersSeeders()
    {
        using var provider = BuildProvider(Configuration(seedDemoData: true));
        using var scope = provider.CreateScope();

        var core = scope.ServiceProvider.GetRequiredService<MythByteDbContext>().GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>();

        Assert.NotNull(core?.Seeder);
        Assert.NotNull(core?.AsyncSeeder);
    }

    [Fact]
    public void RegisterInfrastructure_SeedDemoDataOff_RegistersNoSeeders()
    {
        using var provider = BuildProvider(Configuration());
        using var scope = provider.CreateScope();

        var core = scope.ServiceProvider.GetRequiredService<MythByteDbContext>().GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>();

        Assert.Null(core?.Seeder);
        Assert.Null(core?.AsyncSeeder);
    }

    [Fact]
    public void RegisterInfrastructure_GenericRepository_ResolvesRepository()
    {
        var services = new ServiceCollection();
        services.RegisterInfrastructure(Configuration());
        services.AddScoped<MythByteDbContext>(_ => TestDbContext.CreateSqlite(TimeProvider.System));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var repository = scope.ServiceProvider.GetRequiredService<IRepository<TestEntity>>();

        Assert.IsType<Repository<TestEntity>>(repository);
    }

    [Fact]
    public void RegisterInfrastructure_MissingConnectionString_FailsValidation()
    {
        using var provider = BuildProvider(new ConfigurationBuilder().Build());

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value);
    }

    [Fact]
    public void ValidateContent_RepositoryContent_ReturnsLoadedContent()
    {
        using var provider = BuildProvider(Configuration());

        var content = provider.ValidateContent();

        Assert.Equal(4, content.Skills.Count);
        Assert.Same(content, provider.ValidateContent());
    }

    [Fact]
    public void ValidateContent_MissingDirectory_ThrowsContentValidationException()
    {
        using var provider = BuildProvider(Configuration(contentDirectory: Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}")));

        var exception = Assert.Throws<ContentValidationException>(() => provider.ValidateContent());

        Assert.Contains("skills.json: file is missing.", exception.Errors);
    }

    [Fact]
    public void Migrations_CurrentModel_HasNoPendingModelChanges()
    {
        using var provider = BuildProvider(Configuration());
        using var scope = provider.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<MythByteDbContext>();

        Assert.False(context.Database.HasPendingModelChanges());
        Assert.NotEmpty(context.Database.GetMigrations());
    }

    private static ServiceProvider BuildProvider(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.RegisterInfrastructure(configuration);

        return services.BuildServiceProvider();
    }

    private static IConfiguration Configuration(bool seedDemoData = false, string contentDirectory = "Content")
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = ConnectionString,
                ["Database:SeedDemoData"] = seedDemoData.ToString(),
                ["Content:Directory"] = contentDirectory
            })
            .Build();
    }
}
