namespace MythByte.Client.Updates;

public interface ILauncherStarter
{
    bool IsAvailable { get; }
    bool TryStart();
}
