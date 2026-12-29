using MythByte.Client.Session;
using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.BugReports;
using MythByte.Shared.Responses;

namespace MythByte.Client.Api;

public class ApiClient(HttpClient http, IAuthSession session) : IApiClient
{
    private readonly ApiSender _sender = new(http);

    public Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/register", request);

    public Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", request);

    public Task<ApiResponse<AccountResponse>> GetAccountAsync() =>
        SendAsync<AccountResponse>(HttpMethod.Get, "api/auth/me");

    public Task<ApiResponse<bool>> CreateBugReportAsync(CreateBugReportRequest request) =>
        SendAsync<bool>(HttpMethod.Post, "api/bug-reports", request);

    private Task<ApiResponse<T>> SendAsync<T>(HttpMethod method, string path, object? body = null) =>
        _sender.SendAsync<T>(method, path, session.Token, body);
}
