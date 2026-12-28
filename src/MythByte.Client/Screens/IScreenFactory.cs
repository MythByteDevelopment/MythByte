namespace MythByte.Client.Screens;

public interface IScreenFactory
{
    IScreen CreateTitle();
    IScreen CreateLogin();
    IScreen CreateRegister();
    IScreen CreateConnecting();
    IScreen CreateUpdate(string reason);
    IScreen CreateWorld();
    IScreen CreatePauseMenu();
}
