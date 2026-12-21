using Microsoft.Xna.Framework.Input;

namespace MythByte.Client.Input;

public interface IInputService
{
    string TypedText { get; }
    void Update(KeyboardState keyboard, GamePadState gamePad);
    void AddTypedCharacter(char character);
    bool IsDown(GameAction action);
    bool IsPressed(GameAction action);
    bool IsKeyDown(Keys key);
    bool IsKeyPressed(Keys key);
}
