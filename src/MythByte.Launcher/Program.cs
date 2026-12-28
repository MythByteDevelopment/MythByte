using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MythByte.Launcher;
using MythByte.Launcher.Ui;
using MythByte.Launcher.Updates;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = AppContext.BaseDirectory
});

builder.Configuration.AddJsonFile("launcher.json", optional: false, reloadOnChange: false);
builder.Services.RegisterLauncher(builder.Configuration, LaunchArguments.Parse(args));

using var host = builder.Build();
using var game = host.Services.GetRequiredService<LauncherGame>();

game.Run();
