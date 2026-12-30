using MythByte.Client.Rendering.Fonts;

namespace MythByte.Client.Rendering;

public static class TextWrap
{
    public static IReadOnlyList<string> Lines(string text, int maxWidth, Func<string, int> measure)
    {
        var lines = new List<string>();
        var line = string.Empty;
        var bold = false;

        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && measure(longer) > maxWidth)
            {
                lines.Add(line);
                longer = bold ? TextMarkers.BoldStart + word : word;
            }

            line = longer;
            bold = line.LastIndexOf(TextMarkers.BoldStart) > line.LastIndexOf(TextMarkers.BoldEnd);
        }

        if (line.Length > 0)
            lines.Add(line);

        return lines;
    }

    public static IReadOnlyList<string> TypedLines(string text, int maxWidth, Func<string, int> measure)
    {
        var lines = new List<string>();
        var start = 0;

        while (true)
        {
            var fits = CharactersThatFit(text[start..], maxWidth, measure);
            if (start + fits >= text.Length)
                break;

            var space = text.LastIndexOf(' ', start + fits, fits);
            var end = space < 0 ? start + fits : space + 1;
            lines.Add(text[start..end]);
            start = end;
        }

        lines.Add(text[start..]);

        return lines;
    }

    public static string EndThatFits(string text, int maxWidth, Func<string, int> measure)
    {
        var start = 0;
        while (start < text.Length && measure(text[start..]) > maxWidth)
            start++;

        return text[start..];
    }

    private static int CharactersThatFit(string text, int maxWidth, Func<string, int> measure)
    {
        var fits = Math.Min(1, text.Length);
        var step = 1;

        while (step > 0)
        {
            var next = Math.Min(text.Length, fits + step);
            if (next > fits && measure(text[..next]) <= maxWidth)
            {
                fits = next;
                step *= 2;
            }
            else
            {
                step /= 2;
            }
        }

        return fits;
    }
}
