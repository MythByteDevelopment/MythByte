using MythByte.Client.Input;

namespace MythByte.UnitTests.Client;

public class ControllerDetectionTests
{
    private static string Identifier(byte vendorLow, byte vendorHigh) =>
        new Guid([3, 0, 0, 0, vendorLow, vendorHigh, 0, 0, 0xe6, 0x0c, 0, 0, 0, 0, 0, 0]).ToString();

    [Fact]
    public void Detect_SonyVendorIdWithGenericName_ReturnsPlayStation()
    {
        var result = ControllerDetection.Detect("Wireless Controller", Identifier(0x4c, 0x05));

        Assert.Equal(ControllerType.PlayStation, result);
    }

    [Theory]
    [InlineData("PS4 Controller")]
    [InlineData("PS5 Controller")]
    [InlineData("DualSense Wireless Controller")]
    [InlineData("Sony PlayStation(R)3 Controller")]
    public void Detect_PlayStationName_ReturnsPlayStation(string name)
    {
        var result = ControllerDetection.Detect(name, null);

        Assert.Equal(ControllerType.PlayStation, result);
    }

    [Fact]
    public void Detect_MicrosoftVendorId_ReturnsXbox()
    {
        var result = ControllerDetection.Detect("Xbox Series X Controller", Identifier(0x5e, 0x04));

        Assert.Equal(ControllerType.Xbox, result);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("Generic Gamepad", "not-a-guid")]
    public void Detect_UnknownController_ReturnsXbox(string? name, string? identifier)
    {
        var result = ControllerDetection.Detect(name, identifier);

        Assert.Equal(ControllerType.Xbox, result);
    }
}
