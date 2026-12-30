namespace MythByte.Client.Rendering.Fonts;

public class FontFileException(string directory, IReadOnlyList<string> errors)
    : Exception($"The fonts in '{directory}' are invalid:{Environment.NewLine}{string.Join(Environment.NewLine, errors.Select(error => $"- {error}"))}")
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
