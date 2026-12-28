namespace MythByte.Launcher.Updates;

public class UpdateException(string message, Exception? innerException = null) : Exception(message, innerException);
