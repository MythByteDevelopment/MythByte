namespace MythByte.Shared.Accounts;

public class AuthResponse
{
    public required string Token { get; init; }
    public required DateTime ExpiresAt { get; init; }
    public required AccountResponse Account { get; init; }
}
