using MythByte.Launcher.Updates;

namespace MythByte.UnitTests.Launcher;

public class LaunchArgumentsTests
{
    [Fact]
    public void Parse_FromClient_ReadsProcessId()
    {
        Assert.Equal(1234, LaunchArguments.Parse(["--from-client", "1234"]).ClientProcessId);
    }

    [Theory]
    [InlineData]
    [InlineData("--from-client")]
    [InlineData("--from-client", "abc")]
    [InlineData("--other", "1234")]
    public void Parse_NoProcessId_ReturnsNull(params string[] args)
    {
        Assert.Null(LaunchArguments.Parse(args).ClientProcessId);
    }
}
