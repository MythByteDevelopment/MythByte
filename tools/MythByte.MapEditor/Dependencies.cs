using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Client.Input;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Input;
using MythByte.MapEditor.Options;
using MythByte.MapEditor.Ui;

namespace MythByte.MapEditor;

public static class Dependencies
{
    public static IServiceCollection RegisterMapEditor(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .RegisterOptions(configuration)
            .RegisterInput()
            .RegisterContent()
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
        services.AddSingleton<MapLibrary>();
        services.AddSingleton<TilesetLibrary>();
        services.AddSingleton<SpriteLibrary>();
        services.AddSingleton<StampLibrary>();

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
