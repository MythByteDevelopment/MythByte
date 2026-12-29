namespace MythByte.Client.Rendering.Fonts;

public sealed record FontFileGlyph
{
    public string? Character { get; init; }
    public string? Icon { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public int Baseline { get; init; }
    public int? Advance { get; init; }
    public bool Colored { get; init; }
}
