using Microsoft.Extensions.DependencyInjection;
using MythByte.Application.Discord;

namespace MythByte.Application;

public static class Dependencies
{
    public static IServiceCollection RegisterApplication(this IServiceCollection services)
    {
        services.RegisterServices();

        return services;
    }

    private static IServiceCollection RegisterServices(this IServiceCollection services)
    {
        services.AddScoped<IDiscordOutbox, DiscordOutbox>();

        return services;
    }
}
