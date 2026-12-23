namespace MythByte.Application.Discord;

public interface IDiscordOutbox
{
    Task AddAsync(DiscordMessage message);
}
