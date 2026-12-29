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
            ConflictException => StatusCodes.Status409Conflict,
            TooManyRequestsException => StatusCodes.Status429TooManyRequests,
            BadHttpRequestException badRequest => badRequest.StatusCode,
            _ => StatusCodes.Status500InternalServerError
        };
        var text = exception switch
        {
            _ when statusCode == StatusCodes.Status500InternalServerError => ApiMessages.UnexpectedError,
            BadHttpRequestException => ApiMessages.InvalidRequest,
            _ => TextErrors.TextOf(exception)
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

        if (text is not null)
            await httpContext.Response.WriteFailureAsync(statusCode, text, cancellationToken);
        else
            await httpContext.Response.WriteFailureAsync(statusCode, exception.Message, cancellationToken);

        return true;
    }
}
