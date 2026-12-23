using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;

namespace MythByte.UnitTests.Client;

public class InputServiceTests
{
    private readonly InputService _sut = new(InputMap.Default);

    private static GamePadState Pad(Vector2 leftStick, params Buttons[] buttons) =>
        new(leftStick, Vector2.Zero, 0f, 0f, buttons);

    [Theory]
    [InlineData(Keys.Up, GameAction.Up)]
    [InlineData(Keys.W, GameAction.Up)]
    [InlineData(Keys.Down, GameAction.Down)]
    [InlineData(Keys.S, GameAction.Down)]
    [InlineData(Keys.Left, GameAction.Left)]
    [InlineData(Keys.A, GameAction.Left)]
    [InlineData(Keys.Right, GameAction.Right)]
    [InlineData(Keys.D, GameAction.Right)]
    [InlineData(Keys.Z, GameAction.Confirm)]
    [InlineData(Keys.Enter, GameAction.Confirm)]
    [InlineData(Keys.X, GameAction.Back)]
    [InlineData(Keys.Escape, GameAction.Back)]
    public void IsDown_BoundKey_ReturnsTrue(Keys key, GameAction action)
    {
        _sut.Update(new KeyboardState(key), Pad(Vector2.Zero));

        var result = _sut.IsDown(action);

        Assert.True(result);
    }

    [Theory]
    [InlineData(Buttons.DPadUp, GameAction.Up)]
    [InlineData(Buttons.DPadDown, GameAction.Down)]
    [InlineData(Buttons.DPadLeft, GameAction.Left)]
    [InlineData(Buttons.DPadRight, GameAction.Right)]
    [InlineData(Buttons.A, GameAction.Confirm)]
    [InlineData(Buttons.B, GameAction.Back)]
    [InlineData(Buttons.Start, GameAction.Back)]
    public void IsDown_BoundButton_ReturnsTrue(Buttons button, GameAction action)
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero, button));

        var result = _sut.IsDown(action);

        Assert.True(result);
    }

    [Theory]
    [InlineData(0f, 1f, GameAction.Up)]
    [InlineData(0f, -1f, GameAction.Down)]
    [InlineData(-1f, 0f, GameAction.Left)]
    [InlineData(1f, 0f, GameAction.Right)]
    public void IsDown_LeftStickPushed_ReturnsDirection(float x, float y, GameAction action)
    {
        _sut.Update(new KeyboardState(), Pad(new Vector2(x, y)));

        var result = _sut.IsDown(action);

        Assert.True(result);
    }

    [Fact]
    public void IsDown_LeftStickExactlyAtThreshold_ReturnsFalse()
    {
        _sut.Update(new KeyboardState(), Pad(new Vector2(0f, 0.5f)));

        var result = _sut.IsDown(GameAction.Up);

        Assert.False(result);
    }

    [Fact]
    public void IsDown_NothingPressed_ReturnsFalse()
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero));

        var result = _sut.IsDown(GameAction.Confirm);

        Assert.False(result);
    }

    [Fact]
    public void IsPressed_KeyJustPressed_ReturnsTrue()
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero));
        _sut.Update(new KeyboardState(Keys.Enter), Pad(Vector2.Zero));

        var result = _sut.IsPressed(GameAction.Confirm);

        Assert.True(result);
    }

    [Fact]
    public void IsPressed_KeyHeld_ReturnsFalse()
    {
        _sut.Update(new KeyboardState(Keys.Enter), Pad(Vector2.Zero));
        _sut.Update(new KeyboardState(Keys.Enter), Pad(Vector2.Zero));

        var result = _sut.IsPressed(GameAction.Confirm);

        Assert.False(result);
    }

    [Fact]
    public void IsPressed_KeyHeldThenButtonPressed_ReturnsFalse()
    {
        _sut.Update(new KeyboardState(Keys.Z), Pad(Vector2.Zero));
        _sut.Update(new KeyboardState(Keys.Z), Pad(Vector2.Zero, Buttons.A));

        var result = _sut.IsPressed(GameAction.Confirm);

        Assert.False(result);
    }

    [Fact]
    public void Update_TypedCharacters_AvailableForOneFrame()
    {
        _sut.AddTypedCharacter('m');
        _sut.AddTypedCharacter('\b');

        _sut.Update(new KeyboardState(), Pad(Vector2.Zero));
        var first = _sut.TypedText;
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero));

        Assert.Equal("m\b", first);
        Assert.Equal(string.Empty, _sut.TypedText);
    }

    [Fact]
    public void IsKeyPressed_RawKeyNewlyDown_ReturnsTrue()
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero));
        _sut.Update(new KeyboardState(Keys.Tab), Pad(Vector2.Zero));

        Assert.True(_sut.IsKeyPressed(Keys.Tab));
        Assert.True(_sut.IsKeyDown(Keys.Tab));
    }

    [Fact]
    public void IsKeyPressed_RawKeyHeld_ReturnsFalse()
    {
        _sut.Update(new KeyboardState(Keys.Tab), Pad(Vector2.Zero));
        _sut.Update(new KeyboardState(Keys.Tab), Pad(Vector2.Zero));

        Assert.False(_sut.IsKeyPressed(Keys.Tab));
    }

    [Fact]
    public void ActiveDevice_NothingUsed_IsKeyboard()
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero));

        Assert.Equal(InputDevice.Keyboard, _sut.ActiveDevice);
    }

    [Theory]
    [InlineData(Buttons.A)]
    [InlineData(Buttons.DPadLeft)]
    [InlineData(Buttons.Start)]
    [InlineData(Buttons.RightShoulder)]
    public void ActiveDevice_ButtonPressed_IsGamePad(Buttons button)
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero, button));

        Assert.Equal(InputDevice.GamePad, _sut.ActiveDevice);
    }

    [Fact]
    public void ActiveDevice_StickPushed_IsGamePad()
    {
        _sut.Update(new KeyboardState(), Pad(new Vector2(0f, -1f)));

        Assert.Equal(InputDevice.GamePad, _sut.ActiveDevice);
    }

    [Fact]
    public void ActiveDevice_StickExactlyAtThreshold_StaysKeyboard()
    {
        _sut.Update(new KeyboardState(), Pad(new Vector2(0.5f, 0f)));

        Assert.Equal(InputDevice.Keyboard, _sut.ActiveDevice);
    }

    [Fact]
    public void ActiveDevice_KeyPressedWhileButtonHeld_IsKeyboard()
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero, Buttons.A));
        _sut.Update(new KeyboardState(Keys.M), Pad(Vector2.Zero, Buttons.A));
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero, Buttons.A));

        Assert.Equal(InputDevice.Keyboard, _sut.ActiveDevice);
    }

    [Fact]
    public void ActiveDevice_NoNewInput_KeepsLastDevice()
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero, Buttons.A));
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero));

        Assert.Equal(InputDevice.GamePad, _sut.ActiveDevice);
    }

    [Fact]
    public void ActiveDevice_GamePadDisconnected_IsKeyboard()
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero, Buttons.A));
        _sut.Update(new KeyboardState(), GamePadState.Default);

        Assert.Equal(InputDevice.Keyboard, _sut.ActiveDevice);
    }

    [Fact]
    public void IsGamePadPressed_BoundKeyPressed_ReturnsFalse()
    {
        _sut.Update(new KeyboardState(Keys.Z), Pad(Vector2.Zero));

        Assert.False(_sut.IsGamePadPressed(GameAction.Confirm));
    }

    [Theory]
    [InlineData(Buttons.A, GameAction.Confirm)]
    [InlineData(Buttons.X, GameAction.Erase)]
    [InlineData(Buttons.Y, GameAction.Shift)]
    public void IsGamePadPressed_ButtonHeld_ReturnsTrueOnlyOnFirstFrame(Buttons button, GameAction action)
    {
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero, button));
        var first = _sut.IsGamePadPressed(action);
        _sut.Update(new KeyboardState(), Pad(Vector2.Zero, button));

        Assert.True(first);
        Assert.False(_sut.IsGamePadPressed(action));
    }
}
