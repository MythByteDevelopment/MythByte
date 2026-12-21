using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MythByte.API.Options;
using MythByte.API.Security;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.IntegrationTests.Persistence;
using MythByte.Shared.Security;

namespace MythByte.IntegrationTests.Accounts;

public class TokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    private readonly JwtOptions _jwt = new() { Key = MythByteApiFactory.TestJwtKey, Issuer = "MythByte", ExpiryMinutes = 60 };
    private readonly TokenService _sut;

    public TokenServiceTests()
    {
        _sut = new TokenService(Microsoft.Extensions.Options.Options.Create(_jwt), new FixedTimeProvider(Now));
    }

    private static User User(UserRole role) => new()
    {
        Id = Guid.NewGuid(),
        Username = "Mira",
        Email = "mira@example.com",
        HashedPassword = "hashed",
        Role = role
    };

    [Theory]
    [InlineData(UserRole.Player, Roles.Player)]
    [InlineData(UserRole.Moderator, Roles.Moderator)]
    [InlineData(UserRole.Admin, Roles.Admin)]
    public async Task Create_User_SignsNameIdentifierNameAndRoleClaims(UserRole role, string roleName)
    {
        var user = User(role);

        var token = _sut.Create(user);
        var result = await Validate(token.Token, Now.UtcDateTime);

        Assert.True(result.IsValid);
        Assert.Equal(user.Id.ToString(), result.ClaimsIdentity.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal("Mira", result.ClaimsIdentity.FindFirst(ClaimTypes.Name)?.Value);
        Assert.Equal(roleName, result.ClaimsIdentity.FindFirst(ClaimTypes.Role)?.Value);
    }

    [Fact]
    public void Create_User_ExpiresAfterConfiguredMinutesWithHmacSha256()
    {
        var token = _sut.Create(User(UserRole.Player));
        var jwt = new JsonWebToken(token.Token);

        Assert.Equal(Now.UtcDateTime.AddMinutes(60), token.ExpiresAt);
        Assert.Equal(token.ExpiresAt, jwt.ValidTo);
        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.Alg);
        Assert.Equal("MythByte", jwt.Issuer);
    }

    [Fact]
    public async Task Create_ExpiredToken_FailsWithoutClockSkew()
    {
        var token = _sut.Create(User(UserRole.Player));

        var result = await Validate(token.Token, token.ExpiresAt.AddSeconds(1));

        Assert.False(result.IsValid);
    }

    private Task<TokenValidationResult> Validate(string token, DateTime at) =>
        new JsonWebTokenHandler { MapInboundClaims = false }.ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "MythByte",
            ValidateAudience = false,
            IssuerSigningKey = TokenService.SigningKey(_jwt),
            ClockSkew = TimeSpan.Zero,
            LifetimeValidator = (notBefore, expires, _, _) => notBefore <= at && at < expires
        });
}
