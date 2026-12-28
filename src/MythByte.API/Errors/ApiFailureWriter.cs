using MythByte.Shared.Localization;
using MythByte.Shared.Responses;

namespace MythByte.API.Errors;

public static class ApiFailureWriter
{
    public static Task WriteFailureAsync(this HttpResponse response, int statusCode, TextMessage text, CancellationToken cancellationToken = default)
    {
        var texts = response.HttpContext.RequestServices.GetRequiredService<LanguageCatalog>();

        return response.WriteFailureAsync(statusCode, ApiResponse<object>.Fail(text, texts.InEnglish(text)), cancellationToken);
    }

    public static Task WriteFailureAsync(this HttpResponse response, int statusCode, string message, CancellationToken cancellationToken = default) =>
        response.WriteFailureAsync(statusCode, ApiResponse<object>.Fail(message), cancellationToken);

    private static Task WriteFailureAsync(this HttpResponse response, int statusCode, ApiResponse<object> failure, CancellationToken cancellationToken)
    {
        response.StatusCode = statusCode;

        return response.WriteAsJsonAsync(failure, cancellationToken);
    }
}
