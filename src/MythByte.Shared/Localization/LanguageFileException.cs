namespace MythByte.Shared.Localization;

public class LanguageFileException(string directory, IReadOnlyList<string> errors)
    : Exception($"Language files in '{directory}' are not valid:{Environment.NewLine}- {string.Join(Environment.NewLine + "- ", errors)}")
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
