namespace MythByte.Client.Rendering.Fonts;

public readonly record struct PlacedGlyph(PixelFont Font, Glyph? Glyph, int X, int Width);
