using MythByte.Domain.Entities;

namespace MythByte.Domain.Services;

public interface ITokenService
{
    IssuedToken Create(User user);
}

public record IssuedToken(string Token, DateTime ExpiresAt);
