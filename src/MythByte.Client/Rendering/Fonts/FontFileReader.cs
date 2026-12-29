using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;

namespace MythByte.Client.Rendering.Fonts;

public static class FontFileReader
{
    private const int PngHeaderLength = 24;

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };

    public static PixelFont? Read(string directory, string name, List<string> errors)
    {
        var fileName = $"{name}.json";
        var file = ReadFile(Path.Combine(directory, fileName), fileName, errors);
        if (file is null)
            return null;

        var before = errors.Count;
        if (file.SchemaVersion != FontFile.SupportedSchemaVersion)
            errors.Add($"{fileName}: schemaVersion must be {FontFile.SupportedSchemaVersion}.");
        if (file.CapHeight <= 0)
            errors.Add($"{fileName}: capHeight must be more than 0.");
        if (file.Spacing < 0)
            errors.Add($"{fileName}: spacing must be 0 or more.");
        if (file.Glyphs is not { Count: > 0 })
            errors.Add($"{fileName}: glyphs is required.");

        var texturePath = Path.Combine(directory, file.Image ?? string.Empty);
        var sheet = ReadImageSize(texturePath, file.Image, fileName, errors);
        var glyphs = ReadGlyphs(file.Glyphs ?? [], sheet, fileName, errors);

        return errors.Count == before ? new PixelFont(texturePath, file.CapHeight, file.Spacing, glyphs) : null;
    }

    private static FontFile? ReadFile(string path, string fileName, List<string> errors)
    {
        if (!File.Exists(path))
        {
            errors.Add($"{fileName}: file is missing.");
            return null;
        }

        try
        {
            using var stream = File.OpenRead(path);
            var file = JsonSerializer.Deserialize<FontFile>(stream, JsonOptions);
            if (file is null)
                errors.Add($"{fileName}: file is empty.");

            return file;
        }
        catch (JsonException exception)
        {
            errors.Add($"{fileName}: {exception.Message}");
            return null;
        }
    }

    private static Rectangle? ReadImageSize(string path, string? image, string fileName, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(image))
        {
            errors.Add($"{fileName}: image is required.");
            return null;
        }

        if (!File.Exists(path))
        {
            errors.Add($"{fileName}: image '{image}' is missing.");
            return null;
        }

        var header = new byte[PngHeaderLength];
        using var stream = File.OpenRead(path);
        if (stream.ReadAtLeast(header, header.Length, false) < header.Length || !header.AsSpan().StartsWith(PngSignature))
        {
            errors.Add($"{fileName}: image '{image}' is not a PNG file.");
            return null;
        }

        return new Rectangle(0, 0, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20)));
    }

    private static Dictionary<Rune, Glyph> ReadGlyphs(IReadOnlyList<FontFileGlyph> entries, Rectangle? sheet, string fileName, List<string> errors)
    {
        var glyphs = new Dictionary<Rune, Glyph>();

        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];
            var label = $"{fileName} glyphs[{index}] ({entry.Character ?? entry.Icon})";
            var source = new Rectangle(entry.X, entry.Y, entry.Width, entry.Height);

            if (CharacterOf(entry) is not { } character)
                errors.Add($"{label}: needs one character or the name of an icon ({string.Join(", ", TextMarkers.Icons)}).");
            else if (entry.Width <= 0 || entry.Height <= 0)
                errors.Add($"{label}: width and height must be more than 0.");
            else if (entry.Baseline < 0 || entry.Baseline > entry.Height)
                errors.Add($"{label}: baseline must be between 0 and the height {entry.Height}.");
            else if (entry.Advance <= 0)
                errors.Add($"{label}: advance must be more than 0.");
            else if (sheet is { } area && !area.Contains(source))
                errors.Add($"{label}: lies outside the image of {area.Width} x {area.Height}.");
            else if (!glyphs.TryAdd(character, new Glyph(source, entry.Baseline, entry.Advance ?? entry.Width, entry.Colored)))
                errors.Add($"{label}: is used twice.");
        }

        return glyphs;
    }

    private static Rune? CharacterOf(FontFileGlyph entry)
    {
        if (entry.Character is null)
            return entry.Icon is null ? null : TextMarkers.FindIcon(entry.Icon);

        return entry.Icon is null && entry.Character.Length > 0 && Rune.TryGetRuneAt(entry.Character, 0, out var rune) && rune.Utf16SequenceLength == entry.Character.Length && !TextMarkers.IsMarker(entry.Character[0])
            ? rune
            : null;
    }
}
