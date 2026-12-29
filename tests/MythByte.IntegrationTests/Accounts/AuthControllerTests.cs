using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MythByte.Infrastructure.Persistence;
using MythByte.Shared.Accounts;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;

namespace MythByte.IntegrationTests.Accounts;

public class AuthControllerTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly AuthApiFactory _factory = new();
    private readonly HttpClient _client;

    public AuthControllerTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private Task<HttpResponseMessage> RegisterAsync(string username = "Mira", string email = "mira@example.com", string password = "Secret123") =>
        _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Username = username, Email = email, Password = password });

    private Task<HttpResponseMessage> LoginAsync(string login, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Login = login, Password = password });

    private static async Task<ApiResponse<T>> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ApiResponse<T>>(Json))!;

    [Fact]
    public async Task Register_ValidRequest_StoresBCryptHashAndReturnsPlayerToken()
    {
        var response = await RegisterAsync();
        var body = await ReadAsync<AuthResponse>(response);
        using var scope = _factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<MythByteDbContext>().Users.SingleAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(body.Value!.Token));
        Assert.Equal(AccountRole.Player, body.Value.Account.Role);
        Assert.StartsWith("$2", user.HashedPassword);
        Assert.NotEqual("Secret123", user.HashedPassword);
    }

    [Fact]
    public async Task Register_DuplicateUsernameOtherCase_ReturnsBadRequestEnvelope()
    {
        await RegisterAsync();

        var response = await RegisterAsync(username: "MIRA", email: "other@example.com");
        var body = await ReadAsync<AuthResponse>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(body.Succeeded);
        Assert.Equal("That username is already taken.", body.Message);
        Assert.Equal(AccountMessages.UsernameTaken.Key, body.MessageKey);
    }

    [Fact]
    public async Task Register_WeakPassword_ReturnsBadRequestEnvelope()
    {
        var response = await RegisterAsync(password: "weak");
        var body = await ReadAsync<AuthResponse>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(body.Succeeded);
        Assert.Equal("Password must be 8 to 128 characters.", body.Message);
        Assert.Equal(AccountMessages.PasswordLength.Key, body.MessageKey);
        Assert.Equal(AccountMessages.PasswordLength.Arguments, body.MessageArguments);
    }

    [Fact]
    public async Task Login_NullCharacter_ReturnsBadRequestEnvelope()
    {
        var response = await LoginAsync("mi\0ra", "Secret123");
        var body = await ReadAsync<AuthResponse>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ApiMessages.InvalidRequest.Key, body.MessageKey);
    }

    [Fact]
    public async Task Register_MalformedJson_ReturnsBadRequestEnvelope()
    {
        var response = await _client.PostAsync("/api/auth/register", new StringContent("{not json", System.Text.Encoding.UTF8, "application/json"));
        var body = await ReadAsync<AuthResponse>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(body.Succeeded);
        Assert.Equal("The request is not valid.", body.Message);
        Assert.Equal(ApiMessages.InvalidRequest.Key, body.MessageKey);
    }

    [Theory]
    [InlineData("Mira")]
    [InlineData("MIRA@example.com")]
    public async Task Login_UsernameOrEmail_ReturnsToken(string login)
    {
        await RegisterAsync();

        var response = await LoginAsync(login, "Secret123");
        var body = await ReadAsync<AuthResponse>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Mira", body.Value!.Account.Username);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorizedEnvelope()
    {
        await RegisterAsync();

        var response = await LoginAsync("Mira", "Wrong1234");
        var body = await ReadAsync<AuthResponse>(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Wrong username, email or password.", body.Message);
        Assert.Equal(AccountMessages.InvalidCredentials.Key, body.MessageKey);
    }

    [Theory]
    [InlineData("Mira")]
    [InlineData("ghost")]
    public async Task Login_TooManyFailures_LocksKnownAndUnknownNamesTheSame(string login)
    {
        await RegisterAsync();

        for (var i = 0; i < 5; i++)
        {
            var failed = await LoginAsync(login, "Wrong1234");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
            Assert.Equal(AccountMessages.InvalidCredentials.Key, (await ReadAsync<AuthResponse>(failed)).MessageKey);
        }

        var locked = await LoginAsync(login.ToUpperInvariant(), "Secret123");
        var body = await ReadAsync<AuthResponse>(locked);

        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        Assert.Equal("Too many failed logins. Try again later.", body.Message);
        Assert.Equal(AccountMessages.LoginLocked.Key, body.MessageKey);
    }

    [Fact]
    public async Task Me_WithToken_ReturnsAccount()
    {
        var registered = await ReadAsync<AuthResponse>(await RegisterAsync());
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", registered.Value!.Token);

        var response = await _client.GetAsync("/api/auth/me");
        var body = await ReadAsync<AccountResponse>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(registered.Value.Account.Id, body.Value!.Id);
    }

    [Fact]
    public async Task Me_WithoutToken_ReturnsUnauthorizedEnvelope()
    {
        var response = await _client.GetAsync("/api/auth/me");
        var body = await ReadAsync<AccountResponse>(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(body.Succeeded);
        Assert.Equal("You need to log in first.", body.Message);
        Assert.Equal(ApiMessages.NotLoggedIn.Key, body.MessageKey);
    }

    [Fact]
    public async Task Me_TamperedToken_ReturnsUnauthorizedEnvelope()
    {
        var registered = await ReadAsync<AuthResponse>(await RegisterAsync());
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", registered.Value!.Token + "x");

        var response = await _client.GetAsync("/api/auth/me");
        var body = await ReadAsync<AccountResponse>(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("You need to log in first.", body.Message);
        Assert.Equal(ApiMessages.NotLoggedIn.Key, body.MessageKey);
    }
}
