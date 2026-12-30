namespace MythByte.Shared.World.History;

public class WorldHistorySelection
{
    public const string SettingsLayer = "Settings";

    public Guid? ChangeId { get; init; }
    public Guid? UserId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public string? Layer { get; init; }
    public int? ObjectId { get; init; }
    public int? X { get; init; }
    public int? Y { get; init; }
    public int? Width { get; init; }
    public int? Height { get; init; }
}
