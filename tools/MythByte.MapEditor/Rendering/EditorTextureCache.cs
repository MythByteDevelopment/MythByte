using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MythByte.Client.Rendering;

namespace MythByte.MapEditor.Rendering;

public sealed class EditorTextureCache : ITextureCache, IDisposable
{
    private readonly TextureCache _textures = new();
    private readonly HashSet<string> _broken = new(StringComparer.Ordinal);
    private Texture2D? _placeholder;

    public void Initialize(GraphicsDevice graphicsDevice)
    {
        _textures.Initialize(graphicsDevice);
        _placeholder = new Texture2D(graphicsDevice, 1, 1);
        _placeholder.SetData([EditorColors.Error]);
    }

    public Texture2D Get(string path)
    {
        if (_placeholder is null)
            throw new InvalidOperationException("The texture cache is used before the graphics device exists.");

        if (_broken.Contains(path))
            return _placeholder;

        try
        {
            return _textures.Get(path);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or UnauthorizedAccessException or ArgumentException)
        {
            _broken.Add(path);
            return _placeholder;
        }
    }

    public void Dispose()
    {
        _textures.Dispose();
        _placeholder?.Dispose();
    }
}
