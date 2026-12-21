using MythByte.API;
using MythByte.Application;
using MythByte.Infrastructure;
using MythByte.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .RegisterApplication()
    .RegisterInfrastructure(builder.Configuration)
    .RegisterAPI();

var app = builder.Build();

app.Services.MigrateDatabase();

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program;
