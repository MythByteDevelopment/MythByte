using MythByte.Infrastructure.Security;

namespace MythByte.IntegrationTests.Accounts;

public class BCryptPasswordTests
{
    private readonly BCryptPassword _sut = new();

    [Fact]
    public void Hash_Password_ProducesBCryptHashThatValidates()
    {
        var hash = _sut.Hash("Secret123");

        Assert.StartsWith("$2", hash);
        Assert.NotEqual("Secret123", hash);
        Assert.True(_sut.Validate("Secret123", hash));
    }

    [Fact]
    public void Hash_SamePasswordTwice_UsesDifferentSalts()
    {
        Assert.NotEqual(_sut.Hash("Secret123"), _sut.Hash("Secret123"));
    }

    [Fact]
    public void Validate_WrongPassword_ReturnsFalse()
    {
        var hash = _sut.Hash("Secret123");

        Assert.False(_sut.Validate("Secret124", hash));
    }

    [Fact]
    public void Validate_NotAHash_ReturnsFalse()
    {
        Assert.False(_sut.Validate("Secret123", "plain-text"));
    }

    [Fact]
    public void Validate_NoStoredHash_ReturnsFalse()
    {
        Assert.False(_sut.Validate("Secret123", null));
    }
}
