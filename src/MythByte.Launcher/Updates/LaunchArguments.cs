using System.Globalization;
using MythByte.Client.Updates;

namespace MythByte.Launcher.Updates;

public sealed record LaunchArguments(int? ClientProcessId)
{
    public static LaunchArguments Parse(IReadOnlyList<string> args)
    {
        for (var index = 0; index < args.Count - 1; index++)
        {
            if (args[index] == LauncherContract.FromClientArgument && int.TryParse(args[index + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var processId))
                return new LaunchArguments(processId);
        }

        return new LaunchArguments((int?)null);
    }
}
