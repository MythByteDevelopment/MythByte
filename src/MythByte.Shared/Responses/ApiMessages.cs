using MythByte.Shared.Localization;

namespace MythByte.Shared.Responses;

public static class ApiMessages
{
    public static readonly TextMessage Forbidden = new("error.forbidden");
    public static readonly TextMessage InvalidRequest = new("error.invalid_request");
    public static readonly TextMessage NotLoggedIn = new("error.not_logged_in");
    public static readonly TextMessage ServerUnreachable = new("error.server_unreachable");
    public static readonly TextMessage TooManyRequests = new("error.too_many_requests");
    public static readonly TextMessage UnexpectedError = new("error.unexpected");

    public static TextMessage UnexpectedStatus(int status) => TextMessage.With("error.unexpected_status", ("status", status));
}
