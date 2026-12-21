using MythByte.Application.Accounts;
using MythByte.Shared.Accounts;

namespace MythByte.UnitTests.Application;

public class AccountValidationTests
{
    [Theory]
    [InlineData("", "mira@example.com", "Secret123")]
    [InlineData("ab", "mira@example.com", "Secret123")]
    [InlineData("abcdefghijklmnopqrstuvwxyzabcdefg", "mira@example.com", "Secret123")]
    [InlineData("Mira Moss", "mira@example.com", "Secret123")]
    [InlineData("Mira!", "mira@example.com", "Secret123")]
    [InlineData("Mira", "", "Secret123")]
    [InlineData("Mira", "mira", "Secret123")]
    [InlineData("Mira", "mira@example", "Secret123")]
    [InlineData("Mira", "mira@example.com", "")]
    [InlineData("Mira", "mira@example.com", "Sec123")]
    [InlineData("Mira", "mira@example.com", "secret123")]
    [InlineData("Mira", "mira@example.com", "SECRET123")]
    [InlineData("Mira", "mira@example.com", "SecretPass")]
    public void Validate_InvalidRegisterRequest_ThrowsArgumentException(string username, string email, string password)
    {
        var request = new RegisterRequest { Username = username, Email = email, Password = password };

        Assert.Throws<ArgumentException>(request.Validate);
    }

    [Theory]
    [InlineData("abc", "a@b.co", "Secret12")]
    [InlineData("Mira_Moss_01", "mira.moss+game@example.com", "Very$ecret1")]
    public void Validate_ValidRegisterRequest_DoesNotThrow(string username, string email, string password)
    {
        var request = new RegisterRequest { Username = username, Email = email, Password = password };

        var exception = Record.Exception(request.Validate);

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_UsernameExactlyMaxLength_DoesNotThrow()
    {
        var request = new RegisterRequest { Username = new string('a', 32), Email = "a@b.co", Password = "Secret12" };

        var exception = Record.Exception(request.Validate);

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_PasswordExactlyMinLength_DoesNotThrow()
    {
        var request = new RegisterRequest { Username = "Mira", Email = "a@b.co", Password = "Abcdef12" };

        var exception = Record.Exception(request.Validate);

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("", "Secret123")]
    [InlineData("   ", "Secret123")]
    [InlineData("Mira", "")]
    public void Validate_InvalidLoginRequest_ThrowsArgumentException(string login, string password)
    {
        var request = new LoginRequest { Login = login, Password = password };

        Assert.Throws<ArgumentException>(request.Validate);
    }
}
