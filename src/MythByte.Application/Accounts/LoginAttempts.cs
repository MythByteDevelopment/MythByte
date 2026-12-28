namespace MythByte.Application.Accounts;

public class LoginAttempts
{
    public int Count { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public bool LockReported { get; set; }
}
