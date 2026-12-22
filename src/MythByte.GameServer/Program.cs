using Microsoft.Extensions.Hosting;
using MythByte.Application;
using MythByte.GameServer;
using MythByte.Infrastructure;
using MythByte.Infrastructure.ContentLoading;
using MythByte.Networking;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .RegisterApplication()
    .RegisterInfrastructure(builder.Configuration)
    .RegisterNetworking()
    .RegisterGameServer(builder.Configuration);

var host = builder.Build();

host.Services.ValidateContent();

await host.RunAsync();
