namespace MythByte.MapTool;

public interface IMapToolCommand
{
    string Name { get; }
    string Usage { get; }
    Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output);
}
