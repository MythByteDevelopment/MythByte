using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MythByte.Client.Input;
using MythByte.Launcher.Distribution;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.History;
using MythByte.MapEditor.Input;
using MythByte.MapEditor.Live;
using MythByte.MapEditor.Options;
using MythByte.MapEditor.Server;
using MythByte.MapEditor.Ui;
using MythByte.MapEditor.Updates;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;
using MythByte.Shared.Versioning;

namespace MythByte.MapEditor;

public static class Dependencies
{
    private static readonly TimeSpan ReleaseCheckTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan DownloadStallTimeout = TimeSpan.FromSeconds(30);

    public static IServiceCollection RegisterMapEditor(this IServiceCollection services, IConfiguration configuration, UpdateArguments? arguments = null)
    {
        services
            .RegisterOptions(configuration)
            .RegisterInput()
            .RegisterContent()
            .RegisterServer()
            .RegisterUpdates(arguments ?? new UpdateArguments())
            .RegisterEditor();

        return services;
    }

    private static IServiceCollection RegisterOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<MapEditorOptions>()
            .Bind(configuration.GetSection(MapEditorOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    private static IServiceCollection RegisterInput(this IServiceCollection services)
    {
        services.AddSingleton(InputMap.Default);
        services.AddSingleton<IInputService, InputService>();
        services.AddSingleton<MouseInput>();

        return services;
    }

    private static IServiceCollection RegisterContent(this IServiceCollection services)
    {
        services.AddSingleton<ContentPaths>();
        services.AddSingleton<TilesetLibrary>();
        services.AddSingleton<SpriteLibrary>();
        services.AddSingleton<StampLibrary>();

        return services;
    }

    private static IServiceCollection RegisterServer(this IServiceCollection services)
    {
        services.AddSingleton(_ => LanguageCatalog.Load());
        services.AddSingleton<IDeveloperApi>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<MapEditorOptions>>().Value;

            return new DeveloperApi(DeveloperApi.CreateHttpClient(options.ApiBaseUrl, TimeSpan.FromSeconds(options.ApiTimeoutSeconds)));
        });
        services.AddSingleton<ServerWork>();
        services.AddSingleton<DraftStore>();
        services.AddSingleton<ILiveConnection>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<MapEditorOptions>>().Value;

            return new LiveConnection(provider.GetRequiredService<IDeveloperApi>(), options.ApiBaseUrl, TimeSpan.FromSeconds(options.ApiTimeoutSeconds));
        });
        services.AddSingleton<LiveBatchFormat>();
        services.AddSingleton<LiveSession>();
        services.AddSingleton<MapHistory>();
        services.AddSingleton(provider =>
        {
            var storage = ActivatorUtilities.CreateInstance<MapStorage>(provider);
            storage.Connect();

            return storage;
        });

        return services;
    }

    private static IServiceCollection RegisterUpdates(this IServiceCollection services, UpdateArguments arguments)
    {
        services.AddSingleton(arguments);
        services.AddSingleton(EditorPackage.CurrentPlatform());
        services.AddSingleton<EditorPackage>();
        services.AddSingleton<IEditorProcess, EditorProcess>();
        services.AddSingleton(provider => new ReleaseSource(provider.GetRequiredService<IOptions<MapEditorOptions>>().Value.Repository, DownloadStallTimeout));
        services.AddHttpClient<IReleaseClient, ReleaseClient>((provider, http) =>
        {
            http.BaseAddress = new Uri(provider.GetRequiredService<IOptions<MapEditorOptions>>().Value.ReleasesUrl.TrimEnd('/') + "/");
            http.Timeout = ReleaseCheckTimeout;
            http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MythByte.MapEditor", AppVersion.Of(typeof(Dependencies).Assembly)));
        });
        services.AddSingleton(provider => new EditorUpdater(
            provider.GetRequiredService<IReleaseClient>(),
            provider.GetRequiredService<EditorPackage>(),
            provider.GetRequiredService<IEditorProcess>(),
            new UpdatePaths(AppContext.BaseDirectory, EditorFolders.Update),
            SemanticVersion.Parse(AppVersion.Of(typeof(Dependencies).Assembly))));

        return services;
    }

    private static IServiceCollection RegisterEditor(this IServiceCollection services)
    {
        services.AddSingleton<EditorSession>();
        services.AddSingleton<EditorScreen>();
        services.AddSingleton<MapEditorGame>();

        return services;
    }
}
