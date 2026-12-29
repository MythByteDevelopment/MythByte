using Microsoft.Extensions.DependencyInjection;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;

namespace MythByte.MapTool;

public static class Dependencies
{
    public static IServiceCollection RegisterMapTool(this IServiceCollection services)
    {
        services
            .RegisterServer()
            .RegisterCommands();

        return services;
    }

    private static IServiceCollection RegisterServer(this IServiceCollection services)
    {
        services.AddSingleton(_ => new ServerLogin(url => new DeveloperApi(DeveloperApi.CreateHttpClient(url, TimeSpan.FromSeconds(60))), Console.In, LanguageCatalog.Load()));

        return services;
    }

    private static IServiceCollection RegisterCommands(this IServiceCollection services)
    {
        services.AddSingleton<CommandLine>();
        services.AddSingleton<IMapToolCommand, SyncNamesCommand>();
        services.AddSingleton<IMapToolCommand, ImportMapsCommand>();
        services.AddSingleton<IMapToolCommand, SetRoleCommand>();

        return services;
    }
}
