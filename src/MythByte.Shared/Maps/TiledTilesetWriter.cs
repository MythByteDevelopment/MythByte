using System.Buffers.Binary;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MythByte.Shared.Maps;

public static partial class TiledTilesetWriter
{
    public const int DefaultTileSize = 64;
    public const string Extension = ".tsj";

    private const int PngHeaderLength = 24;
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static string CreateForImage(string imagePath)
    {
        var name = Path.GetFileNameWithoutExtension(imagePath);
        var (width, height) = ReadPngSize(imagePath);
        var (tileWidth, tileHeight) = TileSizeOf(name);

        if (width < tileWidth || height < tileHeight || width % tileWidth != 0 || height % tileHeight != 0)
            throw new InvalidDataException($"'{imagePath}' is {width} x {height}, which does not divide into {tileWidth} x {tileHeight} tiles.");

        var columns = width / tileWidth;
        var tileCount = columns * (height / tileHeight);
        var root = new JsonObject
        {
            ["columns"] = columns,
            ["image"] = Path.GetFileName(imagePath),
            ["imageheight"] = height,
            ["imagewidth"] = width,
            ["margin"] = 0,
            ["name"] = name,
            ["spacing"] = 0,
            ["tilecount"] = tileCount,
            ["tiledversion"] = "1.11.0",
            ["tileheight"] = tileHeight,
            ["tiles"] = NamedTiles(Enumerable.Range(0, tileCount).ToDictionary(id => id, id => $"{name}_{id:000}")),
            ["tilewidth"] = tileWidth,
            ["type"] = "tileset",
            ["version"] = "1.10"
        };

        var path = Path.ChangeExtension(imagePath, Extension);
        File.WriteAllText(path, TiledJsonWriter.Write(root));
        return path;
    }

    public static (int Width, int Height) ReadPngSize(string path)
    {
        var header = new byte[PngHeaderLength];
        using var stream = File.OpenRead(path);

        if (stream.ReadAtLeast(header, PngHeaderLength, false) < PngHeaderLength || !header.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature))
            throw new InvalidDataException($"'{path}' is not a PNG image.");

        return (BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20)));
    }

    internal static JsonArray NamedTiles(IReadOnlyDictionary<int, string> names) =>
        new(names.OrderBy(n => n.Key).Select(n => (JsonNode)new JsonObject
        {
            ["id"] = n.Key,
            ["properties"] = new JsonArray(new JsonObject
            {
                ["name"] = TileNames.TileProperty,
                ["type"] = "string",
                ["value"] = n.Value
            })
        }).ToArray());

    private static (int Width, int Height) TileSizeOf(string name)
    {
        var match = SizeSuffix().Match(name);
        return match.Success && int.TryParse(match.Groups[1].Value, out var width) && int.TryParse(match.Groups[2].Value, out var height) && width > 0 && height > 0
            ? (width, height)
            : (DefaultTileSize, DefaultTileSize);
    }

    [GeneratedRegex(@"_(\d+)x(\d+)$")]
    private static partial Regex SizeSuffix();
}
