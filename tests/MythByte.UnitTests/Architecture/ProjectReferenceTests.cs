using System.Xml.Linq;

namespace MythByte.UnitTests.Architecture;

public class ProjectReferenceTests
{
    [Theory]
    [InlineData("src/MythByte.Domain")]
    [InlineData("src/MythByte.Shared")]
    [InlineData("src/MythByte.Rules", "MythByte.Shared")]
    [InlineData("src/MythByte.Application", "MythByte.Domain", "MythByte.Rules", "MythByte.Shared")]
    [InlineData("src/MythByte.Infrastructure", "MythByte.Application", "MythByte.Domain")]
    [InlineData("src/MythByte.Networking", "MythByte.Shared")]
    [InlineData("src/MythByte.API", "MythByte.Application", "MythByte.Infrastructure", "MythByte.Shared")]
    [InlineData("src/MythByte.GameServer", "MythByte.Application", "MythByte.Infrastructure", "MythByte.Networking", "MythByte.Rules", "MythByte.Shared")]
    [InlineData("src/MythByte.Client", "MythByte.Networking", "MythByte.Rules", "MythByte.Shared")]
    [InlineData("tools/MythByte.BotClient", "MythByte.Networking", "MythByte.Rules", "MythByte.Shared")]
    [InlineData("tools/MythByte.DiscordBot", "MythByte.Application", "MythByte.Infrastructure", "MythByte.Shared")]
    [InlineData("tools/MythByte.MapEditor", "MythByte.Client", "MythByte.Launcher", "MythByte.Rules", "MythByte.Shared")]
    [InlineData("tools/MythByte.MapTool", "MythByte.Shared")]
    public void ProjectReferences_PerProject_MatchTheDependencyRules(string project, params string[] expected)
    {
        var references = ReadProjectReferences(ProjectFile(project));

        Assert.Equal(expected, references.Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("src/MythByte.Client")]
    [InlineData("tools/MythByte.BotClient")]
    [InlineData("tools/MythByte.MapEditor")]
    public void ProjectReferences_ClientSide_NeverReachServerLayers(string project)
    {
        var reachable = ReadAllProjectReferences(ProjectFile(project));

        Assert.DoesNotContain("MythByte.Application", reachable);
        Assert.DoesNotContain("MythByte.Domain", reachable);
        Assert.DoesNotContain("MythByte.Infrastructure", reachable);
    }

    [Fact]
    public void PackageReferences_Rules_AreEmpty()
    {
        var packages = XDocument.Load(ProjectFile("src/MythByte.Rules")).Descendants("PackageReference");

        Assert.Empty(packages);
    }

    [Fact]
    public void Solution_Projects_ContainRules()
    {
        var solution = XDocument.Load(Path.Combine(RepositoryRoot(), "MythByte.slnx"));

        var projects = solution.Descendants("Project").Select(project => project.Attribute("Path")!.Value);

        Assert.Contains("src/MythByte.Rules/MythByte.Rules.csproj", projects);
    }

    private static HashSet<string> ReadAllProjectReferences(string projectFile)
    {
        var found = new HashSet<string>();
        var pending = new Queue<string>([projectFile]);

        while (pending.TryDequeue(out var current))
        {
            foreach (var reference in ReadProjectReferences(current))
            {
                if (found.Add(Path.GetFileNameWithoutExtension(reference)))
                {
                    pending.Enqueue(reference);
                }
            }
        }

        return found;
    }

    private static List<string> ReadProjectReferences(string projectFile)
    {
        var directory = Path.GetDirectoryName(projectFile)!;

        return XDocument.Load(projectFile)
            .Descendants("ProjectReference")
            .Select(reference => reference.Attribute("Include")!.Value.Replace('\\', '/'))
            .Select(include => Path.GetFullPath(Path.Combine(directory, include)))
            .ToList();
    }

    private static string ProjectFile(string project)
    {
        return Path.Combine(RepositoryRoot(), project, $"{Path.GetFileName(project)}.csproj");
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "MythByte.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("MythByte.slnx was not found above the test output folder.");
    }
}
