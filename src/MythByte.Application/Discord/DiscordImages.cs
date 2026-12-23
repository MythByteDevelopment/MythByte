namespace MythByte.Application.Discord;

public static class DiscordImages
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];

    public static string? FileNameOf(byte[] image)
    {
        if (image.AsSpan().StartsWith(Png))
            return "image.png";
        if (image.AsSpan().StartsWith(Jpeg))
            return "image.jpg";

        return null;
    }
}
