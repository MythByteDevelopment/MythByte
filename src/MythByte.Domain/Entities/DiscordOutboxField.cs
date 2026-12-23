namespace MythByte.Domain.Entities;

public class DiscordOutboxField
{
    public required string Name { get; set; }
    public required string Value { get; set; }
    public bool Inline { get; set; }
}
