using MythByte.Launcher.Updates;

namespace MythByte.MapEditor.Updates;

public class UpdateInstaller(EditorPackage package, IEditorProcess process)
{
    public async Task RunAsync(string source, UpdateArguments arguments)
    {
        var target = arguments.InstallTo!;
        IReadOnlyList<string> result = [];
        try
        {
            if (!await process.WaitForExitAsync(arguments.ProcessId).ConfigureAwait(false))
                throw new UpdateException("The map editor did not close. Try the update again.");

            await package.ReplaceAsync(source, target).ConfigureAwait(false);
        }
        catch (UpdateException exception)
        {
            result = UpdateArguments.ForProblem(exception.Message);
        }

        process.Start(package.ExecutableIn(target), result);
    }
}
