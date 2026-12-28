using MythByte.Domain.Services;

namespace MythByte.Infrastructure.Security;

public class BCryptPassword : IPassword
{
    private const int WorkFactor = 12;

    private static readonly string UnknownAccountHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString(), WorkFactor);

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Validate(string password, string? hashedPassword)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hashedPassword ?? UnknownAccountHash) && hashedPassword is not null;
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }
}
