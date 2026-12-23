using Microsoft.Xna.Framework.Input;
using Moq;
using MythByte.Client.Input;
using MythByte.Client.Screens;

namespace MythByte.UnitTests.Client;

public static class FormInput
{
    public static void Press(this IScreen screen, Mock<IInputService> input, Keys key)
    {
        input.Reset();
        input.Setup(i => i.TypedText).Returns(string.Empty);
        input.Setup(i => i.IsKeyPressed(key)).Returns(true);
        screen.Update(0.016f, input.Object);
    }

    public static void PressGamePad(this IScreen screen, Mock<IInputService> input, params GameAction[] actions)
    {
        foreach (var action in actions)
        {
            input.Reset();
            input.Setup(i => i.TypedText).Returns(string.Empty);
            input.Setup(i => i.ActiveDevice).Returns(InputDevice.GamePad);
            input.Setup(i => i.IsGamePadPressed(action)).Returns(true);
            screen.Update(0.016f, input.Object);
        }
    }

    public static void Type(this IScreen screen, Mock<IInputService> input, string text)
    {
        input.Reset();
        input.Setup(i => i.TypedText).Returns(text);
        screen.Update(0.016f, input.Object);
    }

    public static void Idle(this IScreen screen, Mock<IInputService> input)
    {
        input.Reset();
        input.Setup(i => i.TypedText).Returns(string.Empty);
        screen.Update(0.016f, input.Object);
    }
}
