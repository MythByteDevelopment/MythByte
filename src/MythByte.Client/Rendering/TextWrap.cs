namespace MythByte.Client.Rendering;

public static class TextWrap
{
    public static IReadOnlyList<string> Lines(string text, int maxCharacters)
    {
        var lines = new List<string>();
        var line = string.Empty;

        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > maxCharacters)
            {
                lines.Add(line);
                line = string.Empty;
            }

            line = line.Length == 0 ? word : $"{line} {word}";
        }

        if (line.Length > 0)
            lines.Add(line);

        return lines;
    }

    public static IReadOnlyList<string> TypedLines(string text, int maxCharacters)
    {
        var lines = new List<string>();
        var start = 0;

        while (text.Length - start > maxCharacters)
        {
            var space = text.LastIndexOf(' ', start + maxCharacters, maxCharacters);
            var end = space < 0 ? start + maxCharacters : space + 1;
            lines.Add(text[start..end]);
            start = end;
        }

        lines.Add(text[start..]);

        return lines;
    }
}
