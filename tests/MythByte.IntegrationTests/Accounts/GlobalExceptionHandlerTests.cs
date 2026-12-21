using System.Security.Authentication;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using MythByte.API.Errors;
using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;

namespace MythByte.IntegrationTests.Accounts;

public class GlobalExceptionHandlerTests
{
    private readonly GlobalExceptionHandler _sut = new(NullLogger<GlobalExceptionHandler>.Instance);

    public static TheoryData<Exception, int, string> Cases => new()
    {
        { new KeyNotFoundException("Account not found."), StatusCodes.Status404NotFound, "Account not found." },
        { new ArgumentException("Bad input."), StatusCodes.Status400BadRequest, "Bad input." },
        { new AuthenticationException("Nope."), StatusCodes.Status401Unauthorized, "Nope." },
        { new InvalidOperationException("secret stack details"), StatusCodes.Status500InternalServerError, AccountMessages.UnexpectedError }
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task TryHandleAsync_Exception_WritesEnvelopeWithStatus(Exception exception, int status, string message)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var handled = await _sut.TryHandleAsync(context, exception, CancellationToken.None);
        context.Response.Body.Position = 0;
        var body = await JsonSerializer.DeserializeAsync<ApiResponse<object>>(context.Response.Body, JsonSerializerOptions.Web);

        Assert.True(handled);
        Assert.Equal(status, context.Response.StatusCode);
        Assert.False(body!.Succeeded);
        Assert.Equal(message, body.Message);
    }
}
