using MythByte.Shared.Localization;

namespace MythByte.Shared.Responses;

public class ApiResponse<T>
{
    public T? Value { get; init; }
    public bool Succeeded { get; init; }
    public string? Message { get; init; }
    public string? MessageKey { get; init; }
    public IReadOnlyDictionary<string, string>? MessageArguments { get; init; }

    public static ApiResponse<T> Ok(T value, string? message = null) => new()
    {
        Value = value,
        Succeeded = true,
        Message = message
    };

    public static ApiResponse<T> Fail(string message) => new()
    {
        Succeeded = false,
        Message = message
    };

    public static ApiResponse<T> Fail(TextMessage text, string? message = null) => new()
    {
        Succeeded = false,
        Message = message,
        MessageKey = text.Key,
        MessageArguments = text.Arguments
    };
}
