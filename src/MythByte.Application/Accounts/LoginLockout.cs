using Microsoft.Extensions.Options;

namespace MythByte.Application.Accounts;

public class LoginLockout(IOptions<LoginLockoutOptions> options, TimeProvider timeProvider) : ILoginLockout
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(1);

    private readonly LoginLockoutOptions _options = options.Value;
    private readonly Dictionary<string, LoginAttempts> _attempts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _lock = new();
    private DateTimeOffset _nextCleanup = DateTimeOffset.MinValue;

    public bool TryStart(string login)
    {
        lock (_lock)
        {
            var now = timeProvider.GetUtcNow();
            RemoveExpired(now);

            if (!_attempts.TryGetValue(login, out var attempts) || attempts.ExpiresAt <= now)
            {
                attempts = new LoginAttempts { ExpiresAt = now.AddMinutes(_options.WindowMinutes) };
                _attempts[login] = attempts;
            }

            if (attempts.Count >= _options.MaxFailures)
                return false;

            attempts.Count++;
            if (attempts.Count == _options.MaxFailures)
                attempts.ExpiresAt = now.AddMinutes(_options.LockoutMinutes);

            return true;
        }
    }

    public bool Fail(string login)
    {
        lock (_lock)
        {
            if (!_attempts.TryGetValue(login, out var attempts) || attempts.Count < _options.MaxFailures || attempts.LockReported)
                return false;

            attempts.LockReported = true;

            return true;
        }
    }

    public void Reset(string login)
    {
        lock (_lock)
            _attempts.Remove(login);
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        if (now < _nextCleanup)
            return;

        foreach (var login in _attempts.Where(a => a.Value.ExpiresAt <= now).Select(a => a.Key).ToList())
            _attempts.Remove(login);

        _nextCleanup = now + CleanupInterval;
    }
}
