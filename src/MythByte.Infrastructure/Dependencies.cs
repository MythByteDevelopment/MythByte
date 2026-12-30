using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using MythByte.Domain.Repositories;
using MythByte.Domain.Services;
using MythByte.Infrastructure.ContentLoading;
using MythByte.Infrastructure.Options;
using MythByte.Infrastructure.Persistence;
using MythByte.Infrastructure.Repositories;
using MythByte.Infrastructure.Security;
using MythByte.Infrastructure.Seeding;
using MythByte.Shared.Localization;

namespace MythByte.Infrastructure;

public static class Dependencies
{
    public const string MigrationsHistoryTable = "Migrations";

    public static IServiceCollection RegisterInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .RegisterOptions(configuration)
            .RegisterPersistence()
            .RegisterContent()
            .RegisterRepositories()
            .RegisterSecurity();

        return services;
    }

    private static IServiceCollection RegisterOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<ContentOptions>()
            .Bind(configuration.GetSection(ContentOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    private static IServiceCollection RegisterPersistence(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddDbContext<MythByteDbContext>((provider, builder) =>
        {
            var database = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            builder.UseNpgsql(database.ConnectionString, npgsql => npgsql
                .MigrationsHistoryTable(MigrationsHistoryTable)
                .EnableRetryOnFailure());

            if (database.SeedDemoData)
            {
                builder
                    .UseSeeding((context, _) => DatabaseSeeder.Seed(context))
                    .UseAsyncSeeding((context, _, cancellationToken) => DatabaseSeeder.SeedAsync(context, cancellationToken));
            }
        });

        return services;
    }

    private static IServiceCollection RegisterContent(this IServiceCollection services)
    {
        services.AddSingleton(_ => LanguageCatalog.Load());
        services.AddSingleton<IContentLoader, ContentLoader>();
        services.AddSingleton(provider => provider.GetRequiredService<IContentLoader>().Load());

        return services;
    }

    private static IServiceCollection RegisterRepositories(this IServiceCollection services)
    {
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IDiscordOutboxRepository, DiscordOutboxRepository>();
        services.AddScoped<IWorldDocumentRepository, WorldDocumentRepository>();
        services.AddScoped<IWorldHistoryRepository, WorldHistoryRepository>();

        return services;
    }

    private static IServiceCollection RegisterSecurity(this IServiceCollection services)
    {
        services.AddSingleton<IPassword, BCryptPassword>();

        return services;
    }
}
