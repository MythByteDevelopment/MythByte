using Microsoft.Extensions.Options;
using MythByte.Application.World.Live;

namespace MythByte.API.Live;

public class LiveSaver(ILiveWorld live, IOptions<LiveEditingOptions> options, TimeProvider timeProvider) : BackgroundService
{
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await live.SaveChangesAsync(false);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.SaveSeconds), timeProvider);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await live.SaveChangesAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }
}
