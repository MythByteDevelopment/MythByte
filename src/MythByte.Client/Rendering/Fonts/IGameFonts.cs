namespace MythByte.Client.Rendering.Fonts;

public interface IGameFonts
{
    int TextHeight { get; }
    IReadOnlyList<PlacedGlyph> Place(string text, bool title = false);
    int Measure(string text, bool title = false);
}
