using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using MythByte.DiscordBot.Discord;
using MythByte.DiscordBot.Options;
using MythByte.DiscordBot.Outbox;
using MythByte.Shared.Versioning;

namespace MythByte.DiscordBot;

public static class Dependencies
{
    public static IServiceCollection RegisterDiscordBot(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .RegisterOptions(configuration)
            .RegisterDiscord()
            .RegisterOutbox();

        return services;
    }

    private static IServiceCollection RegisterOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<DiscordBotOptions>()
            .Bind(configuration.GetSection(DiscordBotOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<DiscordBotOptions>, DiscordChannelsValidator>();

        return services;
    }

    private static IServiceCollection RegisterDiscord(this IServiceCollection services)
    {
        services
            .AddHttpClient<IDiscordClient, DiscordClient>((provider, http) =>
            {
                var settings = provider.GetRequiredService<IOptions<DiscordBotOptions>>().Value;
                var version = AppVersion.Of(typeof(Dependencies).Assembly);
                http.BaseAddress = new Uri(settings.ApiBaseUrl.TrimEnd('/') + "/");
                http.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bot", settings.Token);
                http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", $"DiscordBot (https://github.com/MythByteDevelopment/MythByte, {version})");
            })
            .RedactLoggedHeaders(["Authorization"]);

        return services;
    }

    private static IServiceCollection RegisterOutbox(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IChannelRateLimiter, ChannelRateLimiter>();
        services.AddScoped<IOutboxPoster, OutboxPoster>();
        services.AddHostedService<OutboxWorker>();

        return services;
    }
}
