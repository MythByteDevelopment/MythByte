namespace MythByte.GameServer.Packets;

public class PacketRateLimiter(int maxPacketsPerSecond, int throttledSecondsBeforeKick)
{
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(1);

    private DateTimeOffset? _windowStart;
    private int _count;
    private bool _throttledThisWindow;
    private int _throttledWindowsInARow;

    public RateLimitDecision Register(DateTimeOffset now)
    {
        if (_windowStart is not { } start || now - start >= Window)
        {
            var followsDirectly = _windowStart is { } previous && now - previous < Window * 2;
            if (!_throttledThisWindow || !followsDirectly)
                _throttledWindowsInARow = 0;

            _windowStart = now;
            _count = 0;
            _throttledThisWindow = false;
        }

        _count++;
        if (_count <= maxPacketsPerSecond)
            return RateLimitDecision.Allowed;

        if (_throttledThisWindow)
            return RateLimitDecision.Dropped;

        _throttledThisWindow = true;
        _throttledWindowsInARow++;
        return _throttledWindowsInARow >= throttledSecondsBeforeKick ? RateLimitDecision.Kick : RateLimitDecision.Throttled;
    }
}
