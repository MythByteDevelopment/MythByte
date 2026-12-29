namespace MythByte.MapEditor.Updates;

public sealed record UpdateArguments(string? InstallTo = null, int ProcessId = 0, string? Problem = null)
{
    private const string InstallToOption = "--install-to";
    private const string ProcessOption = "--wait-for";
    private const string ProblemOption = "--update-problem";

    public static UpdateArguments Parse(IReadOnlyList<string> arguments) =>
        new(ValueOf(arguments, InstallToOption), int.TryParse(ValueOf(arguments, ProcessOption), out var id) ? id : 0, ValueOf(arguments, ProblemOption));

    public static IReadOnlyList<string> ForInstall(string installTo, int processId) => [InstallToOption, installTo, ProcessOption, processId.ToString()];

    public static IReadOnlyList<string> ForProblem(string problem) => [ProblemOption, problem];

    private static string? ValueOf(IReadOnlyList<string> arguments, string option)
    {
        for (var i = 0; i < arguments.Count - 1; i++)
        {
            if (arguments[i] == option)
                return arguments[i + 1];
        }

        return null;
    }
}
