using System.Security.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;

namespace MythByte.API.Errors;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var statusCode = exception switch
        {
            KeyNotFoundException => StatusCodes.Status404NotFound,
            ArgumentException => StatusCodes.Status400BadRequest,
            AuthenticationException => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError
        };
        var text = statusCode == StatusCodes.Status500InternalServerError ? ApiMessages.UnexpectedError : TextErrors.TextOf(exception);

        if (statusCode == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

        if (text is not null)
            await httpContext.Response.WriteFailureAsync(statusCode, text, cancellationToken);
        else
            await httpContext.Response.WriteFailureAsync(statusCode, exception.Message, cancellationToken);

        return true;
    }
}
