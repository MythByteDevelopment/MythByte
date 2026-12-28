using System.Security.Authentication;

namespace MythByte.Shared.Localization;

public static class TextErrors
{
    private const string DataKey = "MythByte.TextMessage";

    public static ArgumentException Invalid(TextMessage message) => new ArgumentException(message.Key).WithText(message);

    public static AuthenticationException Unauthenticated(TextMessage message) => new AuthenticationException(message.Key).WithText(message);

    public static KeyNotFoundException NotFound(TextMessage message) => new KeyNotFoundException(message.Key).WithText(message);

    public static TextMessage? TextOf(Exception exception) => exception.Data[DataKey] as TextMessage;

    private static T WithText<T>(this T exception, TextMessage message) where T : Exception
    {
        exception.Data[DataKey] = message;

        return exception;
    }
}
