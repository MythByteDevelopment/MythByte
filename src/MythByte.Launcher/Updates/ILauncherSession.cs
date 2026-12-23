namespace MythByte.Launcher.Updates;

public interface ILauncherSession
{
    LauncherState State { get; }
    void Start();
    void Play();
    void Cancel();
}
