using Microsoft.Extensions.Options;
using MythByte.Application.World.Backups;

namespace MythByte.API.Live;

public class DailyBackups(IServiceScopeFactory scopes, IOptions<WorldBackupOptions> options, TimeProvider timeProvider, ILogger<DailyBackups> logger) : BackgroundService
{
    public static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);

    private DateTimeOffset _lastDone = DateTimeOffset.MinValue;

    public async Task CheckAsync()
    {
        var now = timeProvider.GetUtcNow();
        var moment = LastMoment(now);
        if (_lastDone >= moment)
            return;

        try
        {
            using var scope = scopes.CreateScope();
            var backups = scope.ServiceProvider.GetRequiredService<IWorldBackupService>();
            await backups.MakeDailyAsync(moment.UtcDateTime);
            await backups.DeleteExpiredAsync();
            _lastDone = now;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The daily backup of the maps failed; trying again in {Minutes} minutes", CheckInterval.TotalMinutes);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval, timeProvider);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await CheckAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private DateTimeOffset LastMoment(DateTimeOffset now)
    {
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero).AddHours(options.Value.DailyHour);

        return today <= now ? today : today.AddDays(-1);
    }
}
