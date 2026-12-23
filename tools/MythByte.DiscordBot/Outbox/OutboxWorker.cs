using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MythByte.DiscordBot.Options;
using MythByte.Shared.Versioning;

namespace MythByte.DiscordBot.Outbox;

public class OutboxWorker(
    IServiceScopeFactory scopes,
    IOptions<DiscordBotOptions> options,
    TimeProvider timeProvider,
    ILogger<OutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = options.Value.Channels.Where(c => c.Value.Enabled).Select(c => c.Key).ToList();
        logger.LogInformation("MythByte Discord bot v{Version} started, channels on: {Channels}",
            AppVersion.Of(typeof(OutboxWorker).Assembly), enabled.Count == 0 ? "none" : string.Join(", ", enabled));

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.PollSeconds), timeProvider);

        try
        {
            do
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<IOutboxPoster>().PostDueAsync(stoppingToken);
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(exception, "Posting the Discord outbox failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
