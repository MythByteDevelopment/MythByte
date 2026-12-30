namespace MythByte.Client.Rendering.Fonts;

public sealed record FontFile
{
    public const int SupportedSchemaVersion = 1;

    public int SchemaVersion { get; init; }
    public string? Image { get; init; }
    public int CapHeight { get; init; }
    public int Spacing { get; init; }
    public IReadOnlyList<FontFileGlyph>? Glyphs { get; init; }
}
