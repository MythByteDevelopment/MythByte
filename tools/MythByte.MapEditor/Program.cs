using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MythByte.MapEditor;
using MythByte.MapEditor.Updates;

var update = UpdateArguments.Parse(args);
if (update.InstallTo is not null)
{
    await new UpdateInstaller(new EditorPackage(EditorPackage.CurrentPlatform()), new EditorProcess()).RunAsync(AppContext.BaseDirectory, update);
    return;
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Configuration
    .AddJsonFile("mapeditor.json")
    .AddCommandLine(args);

builder.Services.RegisterMapEditor(builder.Configuration, update);

using var host = builder.Build();
using var editor = host.Services.GetRequiredService<MapEditorGame>();

host.Services.GetRequiredService<EditorUpdater>().Start(update.Problem);
editor.Run();
