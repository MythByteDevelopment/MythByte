using MythByte.API;
using MythByte.API.Live;
using MythByte.Application;
using MythByte.Infrastructure;
using MythByte.Infrastructure.ContentLoading;
using MythByte.Infrastructure.Persistence;
using MythByte.Shared.World.Live;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .RegisterApplication()
    .RegisterInfrastructure(builder.Configuration)
    .RegisterAPI(builder.Configuration);

var app = builder.Build();

app.Services.ValidateContent();
app.Services.MigrateDatabase();

app.UseExceptionHandler();
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options => options.RouteTemplate = "{documentName}/specifications.json");
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/v1/specifications.json", "MythByte API v1");
        options.RoutePrefix = "api";
    });
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapHub<WorldHub>(LiveHub.Path, options => options.CloseOnAuthenticationExpiration = true).DisableRateLimiting();

app.Run();

public partial class Program;
