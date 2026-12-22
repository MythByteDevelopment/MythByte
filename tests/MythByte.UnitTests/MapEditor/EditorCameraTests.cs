using Microsoft.Xna.Framework;
using Moq;
using MythByte.Client.Rendering;
using MythByte.MapEditor.Rendering;

namespace MythByte.UnitTests.MapEditor;

public class EditorCameraTests
{
    [Fact]
    public void ZoomAt_CursorPosition_KeepsWorldPointUnderCursor()
    {
        var camera = new EditorCamera();
        camera.Pan(100, 60);
        var cursor = new Point(300, 200);
        var before = camera.ToWorld(cursor);

        camera.ZoomAt(cursor, 1);

        Assert.Equal(2f, camera.Zoom);
        Assert.Equal(before, camera.ToWorld(cursor));
    }

    [Theory]
    [InlineData(-10, 0.25f)]
    [InlineData(10, 3f)]
    public void ZoomAt_BeyondLimits_StopsAtLastLevel(int steps, float expected)
    {
        var camera = new EditorCamera();

        camera.ZoomAt(Point.Zero, steps);

        Assert.Equal(expected, camera.Zoom);
    }

    [Fact]
    public void ViewportCanvas_HalfZoom_ScalesAndOffsetsDrawing()
    {
        var target = new Mock<ICanvas>();
        var canvas = new ViewportCanvas(target.Object, new Rectangle(10, 20, 100, 50), 0.5f);

        canvas.Sprite("a.png", new Rectangle(0, 0, 64, 64), new Rectangle(64, 128, 64, 64));

        Assert.Equal((200, 100), (canvas.Width, canvas.Height));
        target.Verify(t => t.Sprite("a.png", new Rectangle(0, 0, 64, 64), new Rectangle(42, 84, 32, 32)), Times.Once);
    }
}
