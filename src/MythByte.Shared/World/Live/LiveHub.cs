namespace MythByte.Shared.World.Live;

public static class LiveHub
{
    public const string Path = "api/world/live";
    public const string Join = "Join";
    public const string Leave = "Leave";
    public const string Edit = "Edit";
    public const string MoveCursor = "MoveCursor";

    public static readonly TimeSpan KeepAlive = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
}
