using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;

namespace MythByte.Client.Api;

public interface IApiClient
{
    Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request);
    Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request);
    Task<ApiResponse<AccountResponse>> GetAccountAsync();
}
