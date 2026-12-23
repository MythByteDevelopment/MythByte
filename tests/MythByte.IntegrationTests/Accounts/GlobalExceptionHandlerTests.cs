using System.Security.Authentication;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MythByte.API.Errors;
using MythByte.Shared.Accounts;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;

namespace MythByte.IntegrationTests.Accounts;

public class GlobalExceptionHandlerTests
{
    private readonly GlobalExceptionHandler _sut = new(NullLogger<GlobalExceptionHandler>.Instance);

    public static TheoryData<Exception, int, string, string?> Cases => new()
    {
        { new KeyNotFoundException("Account not found."), StatusCodes.Status404NotFound, "Account not found.", null },
        { new ArgumentException("Bad input."), StatusCodes.Status400BadRequest, "Bad input.", null },
        { new AuthenticationException("Nope."), StatusCodes.Status401Unauthorized, "Nope.", null },
        { TextErrors.NotFound(AccountMessages.NotFound), StatusCodes.Status404NotFound, "Account not found.", "account.not_found" },
        { TextErrors.Invalid(AccountMessages.UsernameLength), StatusCodes.Status400BadRequest, "Username must be 3 to 32 characters.", "account.username_length" },
        { TextErrors.Unauthenticated(AccountMessages.InvalidCredentials), StatusCodes.Status401Unauthorized, "Wrong username, email or password.", "account.invalid_credentials" },
        { new InvalidOperationException("secret stack details"), StatusCodes.Status500InternalServerError, "Something went wrong. Try again later.", "error.unexpected" }
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task TryHandleAsync_Exception_WritesEnvelopeWithStatus(Exception exception, int status, string message, string? messageKey)
    {
        using var services = new ServiceCollection().AddSingleton(LanguageCatalog.Load()).BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = new MemoryStream();

        var handled = await _sut.TryHandleAsync(context, exception, CancellationToken.None);
        context.Response.Body.Position = 0;
        var body = await JsonSerializer.DeserializeAsync<ApiResponse<object>>(context.Response.Body, JsonSerializerOptions.Web);

        Assert.True(handled);
        Assert.Equal(status, context.Response.StatusCode);
        Assert.False(body!.Succeeded);
        Assert.Equal(message, body.Message);
        Assert.Equal(messageKey, body.MessageKey);
    }
}
