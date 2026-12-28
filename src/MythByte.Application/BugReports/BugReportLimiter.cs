using Microsoft.Extensions.Options;

namespace MythByte.Application.BugReports;

public class BugReportLimiter(IOptions<BugReportOptions> options, TimeProvider timeProvider) : IBugReportLimiter
{
    private readonly TimeSpan _interval = TimeSpan.FromMinutes(options.Value.MinutesBetweenReports);
    private readonly Dictionary<Guid, DateTimeOffset> _nextAllowed = [];
    private readonly Lock _lock = new();

    public bool TryReserve(Guid userId, out TimeSpan wait)
    {
        lock (_lock)
        {
            var now = timeProvider.GetUtcNow();
            RemoveExpired(now);

            if (_nextAllowed.TryGetValue(userId, out var nextAllowed))
            {
                wait = nextAllowed - now;
                return false;
            }

            _nextAllowed[userId] = now + _interval;
            wait = TimeSpan.Zero;

            return true;
        }
    }

    public void Release(Guid userId)
    {
        lock (_lock)
            _nextAllowed.Remove(userId);
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        foreach (var userId in _nextAllowed.Where(n => n.Value <= now).Select(n => n.Key).ToList())
            _nextAllowed.Remove(userId);
    }
}
