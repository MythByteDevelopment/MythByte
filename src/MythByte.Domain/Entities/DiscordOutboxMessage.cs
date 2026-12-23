using MythByte.Domain.Enums;

namespace MythByte.Domain.Entities;

public class DiscordOutboxMessage : Entity
{
    public DiscordMessageType Type { get; set; }
    public required string ChannelKey { get; set; }
    public required string Title { get; set; }
    public required string Text { get; set; }
    public List<DiscordOutboxField> Fields { get; set; } = [];
    public byte[]? Image { get; set; }
    public List<string> ForumTags { get; set; } = [];
    public DiscordOutboxStatus Status { get; set; } = DiscordOutboxStatus.Pending;
    public DateTime? SentAt { get; set; }
    public int Attempts { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public string? LastError { get; set; }
}
