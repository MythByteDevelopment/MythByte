namespace MythByte.Domain.Services;

public interface IPassword
{
    string Hash(string password);
    bool Validate(string password, string? hashedPassword);
}
