namespace MythByte.MapTool;

public class CommandLine(IEnumerable<IMapToolCommand> commands)
{
    private const string Prefix = "dotnet run --project tools/MythByte.MapTool -- ";

    public async Task<int> RunAsync(string[] args, TextWriter output)
    {
        var command = commands.FirstOrDefault(c => args.Length > 0 && c.Name == args[0]);
        if (command is null)
        {
            output.WriteLine("Usage:");
            foreach (var known in commands)
                output.WriteLine("  " + Prefix + known.Usage);
            return 1;
        }

        try
        {
            return await command.RunAsync(args.Skip(1).ToList(), output);
        }
        catch (UsageException)
        {
            output.WriteLine("Usage: " + Prefix + command.Usage);
            return 1;
        }
    }
}
