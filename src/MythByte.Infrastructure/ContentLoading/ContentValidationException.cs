namespace MythByte.Infrastructure.ContentLoading;

public class ContentValidationException(string directory, IReadOnlyList<string> errors)
    : Exception($"Game content in '{directory}' is not valid:{Environment.NewLine}- {string.Join(Environment.NewLine + "- ", errors)}")
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
