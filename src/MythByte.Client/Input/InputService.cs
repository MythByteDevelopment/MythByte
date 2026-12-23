using System.Text;
using Microsoft.Xna.Framework.Input;

namespace MythByte.Client.Input;

public class InputService(InputMap map) : IInputService
{
    private static readonly Buttons[] PhysicalButtons =
    [
        Buttons.A, Buttons.B, Buttons.X, Buttons.Y,
        Buttons.DPadUp, Buttons.DPadDown, Buttons.DPadLeft, Buttons.DPadRight,
        Buttons.Start, Buttons.Back,
        Buttons.LeftShoulder, Buttons.RightShoulder, Buttons.LeftTrigger, Buttons.RightTrigger,
        Buttons.LeftStick, Buttons.RightStick
    ];

    private readonly StringBuilder _pendingText = new();
    private KeyboardState _previousKeyboard;
    private KeyboardState _currentKeyboard;
    private GamePadState _previousGamePad;
    private GamePadState _currentGamePad;

    public string TypedText { get; private set; } = string.Empty;
    public InputDevice ActiveDevice { get; private set; } = InputDevice.Keyboard;
    public ControllerType Controller { get; private set; } = ControllerType.Xbox;

    public void Update(KeyboardState keyboard, GamePadState gamePad)
    {
        _previousKeyboard = _currentKeyboard;
        _previousGamePad = _currentGamePad;
        _currentKeyboard = keyboard;
        _currentGamePad = gamePad;
        TypedText = _pendingText.ToString();
        _pendingText.Clear();
        UpdateActiveDevice();
    }

    public void SetController(string? name, string? identifier) => Controller = ControllerDetection.Detect(name, identifier);

    public void AddTypedCharacter(char character) => _pendingText.Append(character);

    public bool IsDown(GameAction action) => IsActive(action, _currentKeyboard, _currentGamePad);

    public bool IsPressed(GameAction action) =>
        IsActive(action, _currentKeyboard, _currentGamePad) && !IsActive(action, _previousKeyboard, _previousGamePad);

    public bool IsGamePadPressed(GameAction action) =>
        IsGamePadActive(action, _currentGamePad) && !IsGamePadActive(action, _previousGamePad);

    public bool IsKeyDown(Keys key) => _currentKeyboard.IsKeyDown(key);

    public bool IsKeyPressed(Keys key) => _currentKeyboard.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);

    private void UpdateActiveDevice()
    {
        if (_currentKeyboard.GetPressedKeys().Any(key => !_previousKeyboard.IsKeyDown(key)))
            ActiveDevice = InputDevice.Keyboard;
        else if (IsGamePadUsed())
            ActiveDevice = InputDevice.GamePad;
        else if (_previousGamePad.IsConnected && !_currentGamePad.IsConnected)
            ActiveDevice = InputDevice.Keyboard;
    }

    private bool IsGamePadUsed() =>
        PhysicalButtons.Any(button => _currentGamePad.IsButtonDown(button) && !_previousGamePad.IsButtonDown(button))
        || (IsStickPushed(_currentGamePad) && !IsStickPushed(_previousGamePad));

    private bool IsStickPushed(GamePadState gamePad)
    {
        var stick = gamePad.ThumbSticks.Left;
        return Math.Abs(stick.X) > map.StickThreshold || Math.Abs(stick.Y) > map.StickThreshold;
    }

    private bool IsActive(GameAction action, KeyboardState keyboard, GamePadState gamePad) =>
        (map.KeyBindings.TryGetValue(action, out var keys) && keys.Any(keyboard.IsKeyDown)) || IsGamePadActive(action, gamePad);

    private bool IsGamePadActive(GameAction action, GamePadState gamePad)
    {
        if (map.ButtonBindings.TryGetValue(action, out var buttons) && buttons.Any(gamePad.IsButtonDown))
            return true;

        var stick = gamePad.ThumbSticks.Left;
        return action switch
        {
            GameAction.Up => stick.Y > map.StickThreshold,
            GameAction.Down => stick.Y < -map.StickThreshold,
            GameAction.Left => stick.X < -map.StickThreshold,
            GameAction.Right => stick.X > map.StickThreshold,
            _ => false
        };
    }
}
