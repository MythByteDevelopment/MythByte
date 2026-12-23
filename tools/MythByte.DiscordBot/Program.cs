using Microsoft.Extensions.Hosting;
using MythByte.Application;
using MythByte.DiscordBot;
using MythByte.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .RegisterApplication()
    .RegisterInfrastructure(builder.Configuration)
    .RegisterDiscordBot(builder.Configuration);

var host = builder.Build();

await host.RunAsync();
