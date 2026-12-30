using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;
using MythByte.Client.Rendering.Fonts;
using MythByte.Client.Ui;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Install;
using MythByte.Launcher.Options;
using MythByte.Launcher.Ui;
using MythByte.Launcher.Updates;
using MythByte.Shared.Localization;
using MythByte.Shared.Versioning;

namespace MythByte.Launcher;

public static class Dependencies
{
    public static IServiceCollection RegisterLauncher(this IServiceCollection services, IConfiguration configuration, LaunchArguments arguments)
    {
        services
            .RegisterOptions(configuration)
            .RegisterReleases()
            .RegisterInstall()
            .RegisterUpdates(arguments)
            .RegisterUi();

        return services;
    }

    private static IServiceCollection RegisterOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<LauncherOptions>()
            .Bind(configuration.GetSection(LauncherOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    private static IServiceCollection RegisterReleases(this IServiceCollection services)
    {
        services.AddSingleton(ClientPlatform.Current());
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<LauncherOptions>>().Value;

            return new ReleaseSource(options.Repository, TimeSpan.FromSeconds(options.StallTimeoutSeconds));
        });
        services.AddHttpClient<IReleaseClient, ReleaseClient>((provider, http) =>
        {
            var options = provider.GetRequiredService<IOptions<LauncherOptions>>().Value;
            http.BaseAddress = new Uri(options.ApiBaseUrl.EndsWith('/') ? options.ApiBaseUrl : options.ApiBaseUrl + "/");
            http.Timeout = TimeSpan.FromSeconds(options.RequestTimeoutSeconds);
            http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MythByte.Launcher", AppVersion.Of(typeof(Dependencies).Assembly)));
        });

        return services;
    }

    private static IServiceCollection RegisterInstall(this IServiceCollection services)
    {
        services.AddSingleton<InstallPaths>();
        services.AddSingleton<IClientInstaller, ClientInstaller>();
        services.AddSingleton<IClientProcess, ClientProcess>();

        return services;
    }

    private static IServiceCollection RegisterUpdates(this IServiceCollection services, LaunchArguments arguments)
    {
        services.AddSingleton(arguments);
        services.AddSingleton<ILauncherSession, LauncherSession>();

        return services;
    }

    private static IServiceCollection RegisterUi(this IServiceCollection services)
    {
        services.AddSingleton(_ => LanguageCatalog.Load());
        services.AddSingleton<ILocalizer>(provider => new Localizer(
            provider.GetRequiredService<LanguageCatalog>(),
            LanguageCatalog.English,
            provider.GetRequiredService<ILogger<Localizer>>()));
        services.AddSingleton(InputMap.Default);
        services.AddSingleton<IInputService, InputService>();
        services.AddSingleton<IButtonPrompts, ButtonPrompts>();
        services.AddSingleton<ITextureCache, TextureCache>();
        services.AddSingleton<IGameFonts>(provider => new GameFonts(GameFonts.DefaultDirectory, provider.GetRequiredService<ILogger<GameFonts>>()));
        services.AddSingleton<LauncherScreen>();
        services.AddSingleton<LauncherGame>();

        return services;
    }
}
