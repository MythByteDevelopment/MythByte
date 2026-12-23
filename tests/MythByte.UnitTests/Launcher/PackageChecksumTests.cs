using MythByte.Launcher.Distribution;

namespace MythByte.UnitTests.Launcher;

public class PackageChecksumTests
{
    private const string Hash = "1712ff3cb25ada21fa7e9e2b48457dfd0f6c0b9cf8d7e7f6d372baf08dfb64db";

    [Theory]
    [InlineData(Hash + "  game.zip\n")]
    [InlineData(Hash + " *game.zip\r\n")]
    public void Read_ShaSumLine_ReturnsHash(string content)
    {
        Assert.Equal(Hash, PackageChecksum.Read(content, "game.zip"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(Hash)]
    [InlineData(Hash + "  other.zip")]
    [InlineData("1234  game.zip")]
    public void Read_NoHashForFile_ReturnsNull(string content)
    {
        Assert.Null(PackageChecksum.Read(content, "game.zip"));
    }
}
