namespace MythByte.Shared.Accounts;

public class AccountResponse
{
    public required Guid Id { get; init; }
    public required string Username { get; init; }
    public required string Email { get; init; }
    public required AccountRole Role { get; init; }
}
