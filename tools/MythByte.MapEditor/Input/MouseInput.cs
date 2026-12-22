using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace MythByte.MapEditor.Input;

public class MouseInput
{
    private MouseState _previous;
    private MouseState _current;

    public Point Position => _current.Position;
    public Point Movement => _current.Position - _previous.Position;
    public int WheelSteps => Math.Sign(_current.ScrollWheelValue - _previous.ScrollWheelValue);
    public bool LeftDown => _current.LeftButton == ButtonState.Pressed;
    public bool LeftPressed => LeftDown && _previous.LeftButton == ButtonState.Released;
    public bool LeftReleased => !LeftDown && _previous.LeftButton == ButtonState.Pressed;
    public bool RightDown => _current.RightButton == ButtonState.Pressed;
    public bool RightPressed => RightDown && _previous.RightButton == ButtonState.Released;
    public bool RightReleased => !RightDown && _previous.RightButton == ButtonState.Pressed;
    public bool MiddleDown => _current.MiddleButton == ButtonState.Pressed;

    public void Update(MouseState mouse)
    {
        _previous = _current;
        _current = mouse;
    }
}
