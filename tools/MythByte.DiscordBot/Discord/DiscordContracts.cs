namespace MythByte.DiscordBot.Discord;

public record DiscordEmbedField(string Name, string Value, bool Inline);

public record DiscordEmbedFooter(string? Text);

public record DiscordEmbedImage(string Url);

public record DiscordEmbed(
    string? Title,
    string? Description,
    int? Color,
    DateTime? Timestamp,
    IReadOnlyList<DiscordEmbedField>? Fields,
    DiscordEmbedFooter? Footer,
    DiscordEmbedImage? Image);

public record DiscordAllowedMentions(IReadOnlyList<string> Parse);

public record DiscordAttachment(int Id, string Filename);

public record DiscordMessagePayload(
    IReadOnlyList<DiscordEmbed> Embeds,
    DiscordAllowedMentions AllowedMentions,
    IReadOnlyList<DiscordAttachment>? Attachments);

public record DiscordForumPostPayload(string Name, IReadOnlyList<string> AppliedTags, DiscordMessagePayload Message);

public record DiscordForumTag(string Id, string Name);

public record DiscordChannel(string Id, IReadOnlyList<DiscordForumTag>? AvailableTags);

public record DiscordPostedMessage(string Id, IReadOnlyList<DiscordEmbed>? Embeds);

public record DiscordThread(string Id, string? Name, string? ParentId);

public record DiscordThreadList(IReadOnlyList<DiscordThread>? Threads);

public record DiscordRateLimit(double RetryAfter);
