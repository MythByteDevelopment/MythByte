using System.Text;

namespace MythByte.Client.Rendering.Fonts;

public sealed class PixelFont(string texturePath, int capHeight, int spacing, IReadOnlyDictionary<Rune, Glyph> glyphs)
{
    public string TexturePath { get; } = texturePath;
    public int CapHeight { get; } = capHeight;
    public int Spacing { get; } = spacing;
    public int BoxWidth { get; } = capHeight * 3 / 4;
    public IReadOnlyDictionary<Rune, Glyph> Glyphs { get; } = glyphs;
}
