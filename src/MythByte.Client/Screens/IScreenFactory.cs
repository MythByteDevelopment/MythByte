using MythByte.Client.World;

namespace MythByte.Client.Screens;

public interface IScreenFactory
{
    IScreen CreateTitle();
    IScreen CreateLogin();
    IScreen CreateRegister();
    IScreen CreateConnecting();
    IScreen CreateUpdate(string reason);
    IScreen CreateWorld();
    IScreen CreatePauseMenu(IWorldScene scene);
    IScreen CreateBugReport(IWorldScene scene);
}
