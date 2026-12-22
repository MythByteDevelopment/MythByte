using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Rendering;

public class EditorCamera
{
    public static readonly IReadOnlyList<float> ZoomLevels = [0.25f, 0.5f, 1f, 2f, 3f];

    private const int ActualSizeIndex = 2;
    private const int Margin = 32;

    private int _zoomIndex = ActualSizeIndex;

    public Vector2 TopLeft { get; private set; }
    public float Zoom => ZoomLevels[_zoomIndex];

    public void Pan(float screenX, float screenY) => TopLeft += new Vector2(screenX, screenY) / Zoom;

    public void ZoomAt(Point screenOffset, int steps)
    {
        var world = TopLeft + screenOffset.ToVector2() / Zoom;
        _zoomIndex = Math.Clamp(_zoomIndex + steps, 0, ZoomLevels.Count - 1);
        TopLeft = world - screenOffset.ToVector2() / Zoom;
    }

    public void MoveTo(Vector2 topLeft) => TopLeft = topLeft;

    public void ShowActualSize(Point screenOffset) => ZoomAt(screenOffset, ActualSizeIndex - _zoomIndex);

    public void KeepInReach(Point mapSize, Point viewSize)
    {
        var view = viewSize.ToVector2() / Zoom;
        TopLeft = new Vector2(
            Math.Clamp(TopLeft.X, -Margin / Zoom, Math.Max(-Margin / Zoom, mapSize.X + Margin / Zoom - view.X)),
            Math.Clamp(TopLeft.Y, -Margin / Zoom, Math.Max(-Margin / Zoom, mapSize.Y + Margin / Zoom - view.Y)));
    }

    public Point ToWorld(Point screenOffset)
    {
        var world = TopLeft + screenOffset.ToVector2() / Zoom;
        return new Point((int)MathF.Floor(world.X), (int)MathF.Floor(world.Y));
    }
}
