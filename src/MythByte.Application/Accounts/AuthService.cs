using System.Security.Authentication;
using Microsoft.Extensions.Logging;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Domain.Services;
using MythByte.Shared.Accounts;

namespace MythByte.Application.Accounts;

public class AuthService(
    IUserRepository users,
    IPassword password,
    ITokenService tokens,
    ILoginLockout lockout,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        request.Validate();

        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await users.GetByUsernameAsync(username) is not null)
            throw new ArgumentException(AccountMessages.UsernameTaken);
        if (await users.GetByEmailAsync(email) is not null)
            throw new ArgumentException(AccountMessages.EmailTaken);

        var user = new User
        {
            Username = username,
            Email = email,
            HashedPassword = password.Hash(request.Password),
            Role = UserRole.Player
        };

        await users.AddAsync(user);

        return user.ToAuthResponse(tokens.Create(user));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        request.Validate();

        var login = request.Login.Trim();
        var isEmail = login.Contains('@');
        var user = isEmail
            ? await users.GetByEmailAsync(login.ToLowerInvariant())
            : await users.GetByUsernameAsync(login);

        var lockoutKey = (isEmail ? user?.Email : user?.Username) ?? login;

        if (!lockout.TryStart(lockoutKey))
            throw new AuthenticationException(AccountMessages.LoginLocked);

        var passwordMatches = password.Validate(request.Password, user?.HashedPassword);
        if (user is null || user.DeletedAt is not null || !passwordMatches)
        {
            if (lockout.Fail(lockoutKey))
                logger.LogWarning("Login locked after too many failed attempts for account {UserId}", user?.Id.ToString() ?? "unknown");

            throw new AuthenticationException(AccountMessages.InvalidCredentials);
        }

        lockout.Reset(user.Username);
        lockout.Reset(user.Email);

        return user.ToAuthResponse(tokens.Create(user));
    }

    public async Task<AccountResponse> GetAccountAsync(Guid userId)
    {
        var user = await users.GetByIdAsync(userId) ?? throw new KeyNotFoundException("Account not found.");

        return user.ToAccountResponse();
    }
}
