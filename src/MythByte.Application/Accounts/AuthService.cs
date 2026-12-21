using System.Security.Authentication;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Domain.Services;
using MythByte.Shared.Accounts;

namespace MythByte.Application.Accounts;

public class AuthService(IUserRepository users, IPassword password, ITokenService tokens) : IAuthService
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
        var user = login.Contains('@')
            ? await users.GetByEmailAsync(login.ToLowerInvariant())
            : await users.GetByUsernameAsync(login);

        if (user is null || user.DeletedAt is not null || !password.Validate(request.Password, user.HashedPassword))
            throw new AuthenticationException(AccountMessages.InvalidCredentials);

        return user.ToAuthResponse(tokens.Create(user));
    }

    public async Task<AccountResponse> GetAccountAsync(Guid userId)
    {
        var user = await users.GetByIdAsync(userId) ?? throw new KeyNotFoundException("Account not found.");

        return user.ToAccountResponse();
    }
}
