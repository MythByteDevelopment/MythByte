using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MythByte.Client.Api;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Maps;
using MythByte.Client.Options;
using MythByte.Client.Rendering;
using MythByte.Client.Screens;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Localization;

namespace MythByte.Client;

public static class Dependencies
{
    public static IServiceCollection RegisterClient(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .RegisterOptions(configuration)
            .RegisterLocalization()
            .RegisterInput()
            .RegisterApi()
            .RegisterContent()
            .RegisterScreens()
            .RegisterGame();

        return services;
    }

    private static IServiceCollection RegisterOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<ClientOptions>()
            .Bind(configuration.GetSection(ClientOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    private static IServiceCollection RegisterLocalization(this IServiceCollection services)
    {
        services.AddSingleton(_ => LanguageCatalog.Load());
        services.AddSingleton<ILocalizer, Localizer>();

        return services;
    }

    private static IServiceCollection RegisterInput(this IServiceCollection services)
    {
        services.AddSingleton(InputMap.Default);
        services.AddSingleton<IInputService, InputService>();

        return services;
    }

    private static IServiceCollection RegisterApi(this IServiceCollection services)
    {
        services.AddSingleton<IAuthSession, AuthSession>();
        services.AddHttpClient<IApiClient, ApiClient>((provider, http) =>
        {
            var options = provider.GetRequiredService<IOptions<ClientOptions>>().Value;
            http.BaseAddress = new Uri(options.ApiBaseUrl.EndsWith('/') ? options.ApiBaseUrl : options.ApiBaseUrl + "/");
            http.Timeout = TimeSpan.FromSeconds(options.ApiTimeoutSeconds);
        });

        return services;
    }

    private static IServiceCollection RegisterContent(this IServiceCollection services)
    {
        services.AddSingleton<ITextureCache, TextureCache>();
        services.AddSingleton<IMapLoader, MapLoader>();

        return services;
    }

    private static IServiceCollection RegisterScreens(this IServiceCollection services)
    {
        services.AddSingleton<IButtonPrompts, ButtonPrompts>();
        services.AddSingleton<IScreenManager, ScreenManager>();
        services.AddSingleton<IScreenFactory, ScreenFactory>();

        return services;
    }

    private static IServiceCollection RegisterGame(this IServiceCollection services)
    {
        services.AddSingleton<MythByteGame>();

        return services;
    }
}
