using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MythByte.Client.Rendering.Fonts;
using MythByte.Shared.Validation;

namespace MythByte.Client.Rendering;

public class Screenshots(ITextureCache textures, IGameFonts fonts) : IScreenshots
{
    public const int Width = VirtualScreen.Width / 2;
    public const int Height = VirtualScreen.Height / 2;

    private GraphicsDevice? _graphicsDevice;

    public void Initialize(GraphicsDevice graphicsDevice) => _graphicsDevice = graphicsDevice;

    public byte[]? Take(Action<ICanvas> draw)
    {
        if (_graphicsDevice is null)
            return null;

        using var spriteBatch = new SpriteBatch(_graphicsDevice);
        using var canvas = new Canvas(spriteBatch, _graphicsDevice, textures, fonts);
        using var screen = new VirtualScreen(_graphicsDevice);
        using var target = new RenderTarget2D(_graphicsDevice, Width, Height);

        screen.Begin();
        _graphicsDevice.Clear(Palette.Background);
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        draw(canvas);
        spriteBatch.End();

        _graphicsDevice.SetRenderTarget(target);
        spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
        spriteBatch.Draw(screen.Target, new Rectangle(0, 0, Width, Height), Color.White);
        spriteBatch.End();
        _graphicsDevice.SetRenderTarget(null);

        using var stream = new MemoryStream();
        target.SaveAsJpeg(stream, Width, Height);

        return stream.Length <= FieldLimits.BugReportScreenshotMaxBytes ? stream.ToArray() : null;
    }
}
