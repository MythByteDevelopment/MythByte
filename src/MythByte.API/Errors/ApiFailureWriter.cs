using MythByte.Shared.Responses;

namespace MythByte.API.Errors;

public static class ApiFailureWriter
{
    public static Task WriteFailureAsync(this HttpResponse response, int statusCode, string message, CancellationToken cancellationToken = default)
    {
        response.StatusCode = statusCode;

        return response.WriteAsJsonAsync(ApiResponse<object>.Fail(message), cancellationToken);
    }
}
