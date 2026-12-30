using MythByte.Launcher.Distribution;

namespace MythByte.MapEditor.Updates;

public sealed record UpdateState(UpdatePhase Phase, SemanticVersion? NewVersion = null, int Percent = 0, string Message = "")
{
    public bool IsBusy => Phase is UpdatePhase.Downloading or UpdatePhase.Installing or UpdatePhase.Restarting;
}
