using System.Collections.Concurrent;
using System.Text;
using Microsoft.Extensions.Logging;

namespace MythByte.Client.Rendering.Fonts;

public class GameFonts : IGameFonts
{
    private const int BoxGap = 2;

    private readonly PixelFont _regular;
    private readonly PixelFont _bold;
    private readonly PixelFont _icons;
    private readonly ILogger<GameFonts> _logger;
    private readonly ConcurrentDictionary<Rune, bool> _reported = new();

    public GameFonts(string directory, ILogger<GameFonts> logger)
    {
        _logger = logger;

        var errors = new List<string>();
        var regular = FontFileReader.Read(directory, "regular", errors);
        var bold = FontFileReader.Read(directory, "bold", errors);
        var icons = FontFileReader.Read(directory, "icons", errors);

        if (regular is null || bold is null || icons is null)
            throw new FontFileException(directory, errors);

        (_regular, _bold, _icons) = (regular, bold, icons);
    }

    public static string DefaultDirectory => Path.Combine(AppContext.BaseDirectory, "Content", "Fonts");

    public int TextHeight => _regular.CapHeight;

    public IReadOnlyList<PlacedGlyph> Place(string text, bool title = false)
    {
        var placed = new List<PlacedGlyph>(text.Length);
        var font = title ? _bold : _regular;
        var x = 0;

        foreach (var character in text.EnumerateRunes())
        {
            if (character.Value is TextMarkers.BoldStart or TextMarkers.BoldEnd)
            {
                if (!title)
                    font = character.Value == TextMarkers.BoldStart ? _bold : _regular;
                continue;
            }

            var next = PlaceAt(character, font, x);
            placed.Add(next);
            x += next.Width + font.Spacing;
        }

        return placed;
    }

    public int Measure(string text, bool title = false) =>
        Place(text, title) is [.., var last] ? last.X + last.Width : 0;

    private PlacedGlyph PlaceAt(Rune character, PixelFont font, int x)
    {
        if (font.Glyphs.TryGetValue(character, out var glyph))
            return new PlacedGlyph(font, glyph, x, glyph.Advance);

        if (_icons.Glyphs.TryGetValue(character, out var icon))
            return new PlacedGlyph(_icons, icon, x, icon.Advance);

        if (_reported.TryAdd(character, true))
            _logger.LogWarning("Character U+{Code:X4} is not in the font {Font}", character.Value, Path.GetFileNameWithoutExtension(font.TexturePath));

        return new PlacedGlyph(font, null, x, font.BoxWidth + BoxGap);
    }
}
