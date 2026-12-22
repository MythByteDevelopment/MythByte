using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MythByte.MapEditor;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Configuration
    .AddJsonFile("mapeditor.json")
    .AddCommandLine(args);

builder.Services.RegisterMapEditor(builder.Configuration);

using var host = builder.Build();
using var editor = host.Services.GetRequiredService<MapEditorGame>();

editor.Run();
