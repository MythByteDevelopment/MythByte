namespace MythByte.Shared.Responses;

public class TooManyRequestsException(string message) : Exception(message);
