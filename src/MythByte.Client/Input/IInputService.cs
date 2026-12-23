using Microsoft.Xna.Framework.Input;

namespace MythByte.Client.Input;

public interface IInputService
{
    string TypedText { get; }
    InputDevice ActiveDevice { get; }
    ControllerType Controller { get; }
    void Update(KeyboardState keyboard, GamePadState gamePad);
    void SetController(string? name, string? identifier);
    void AddTypedCharacter(char character);
    bool IsDown(GameAction action);
    bool IsPressed(GameAction action);
    bool IsGamePadPressed(GameAction action);
    bool IsKeyDown(Keys key);
    bool IsKeyPressed(Keys key);
}
