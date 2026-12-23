namespace MythByte.Client.Input;

public static class ControllerDetection
{
    private const string SonyVendorId = "054c";
    private static readonly string[] PlayStationNames = ["PlayStation", "DualShock", "DualSense", "PS3", "PS4", "PS5"];

    public static ControllerType Detect(string? name, string? identifier)
    {
        var isSony = Guid.TryParse(identifier, out var guid) && guid.ToString().Split('-')[1] == SonyVendorId;
        var hasPlayStationName = name is not null && PlayStationNames.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase));

        return isSony || hasPlayStationName ? ControllerType.PlayStation : ControllerType.Xbox;
    }
}
