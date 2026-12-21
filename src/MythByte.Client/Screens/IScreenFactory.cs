namespace MythByte.Client.Screens;

public interface IScreenFactory
{
    IScreen CreateTitle();
    IScreen CreateLogin();
    IScreen CreateRegister();
    IScreen CreateWorld();
    IScreen CreatePauseMenu();
}
