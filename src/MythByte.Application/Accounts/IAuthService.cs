using MythByte.Shared.Accounts;

namespace MythByte.Application.Accounts;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AccountResponse> GetAccountAsync(Guid userId);
}
