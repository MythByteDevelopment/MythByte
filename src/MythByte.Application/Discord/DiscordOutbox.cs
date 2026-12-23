using MythByte.Domain.Repositories;

namespace MythByte.Application.Discord;

public class DiscordOutbox(IDiscordOutboxRepository messages) : IDiscordOutbox
{
    public async Task AddAsync(DiscordMessage message)
    {
        message.Validate();

        var resolved = message.WithPlayerName();
        resolved.Validate();

        await messages.AddAsync(resolved.ToOutboxMessage());
    }
}
