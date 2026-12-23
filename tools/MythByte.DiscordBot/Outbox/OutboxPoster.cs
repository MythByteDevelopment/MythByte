using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MythByte.DiscordBot.Discord;
using MythByte.DiscordBot.Options;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Validation;

namespace MythByte.DiscordBot.Outbox;

public class OutboxPoster(
    IDiscordOutboxRepository messages,
    IDiscordClient discord,
    IChannelRateLimiter rateLimiter,
    IOptions<DiscordBotOptions> options,
    TimeProvider timeProvider,
    ILogger<OutboxPoster> logger) : IOutboxPoster
{
    private const int SkipBatchSize = 50;

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public async Task PostDueAsync(CancellationToken cancellationToken)
    {
        foreach (var channelKey in await messages.GetDueChannelKeysAsync(Now, cancellationToken))
        {
            var channel = options.Value.Channels.GetValueOrDefault(channelKey);

            if (channel is not { Enabled: true, ChannelId: { } channelId })
            {
                await SkipAsync(channelKey, channel is not null, cancellationToken);
                continue;
            }

            if (!await PostChannelAsync(channelKey, channelId, channel.IsForum, cancellationToken))
                return;
        }
    }

    private async Task SkipAsync(string channelKey, bool isConfigured, CancellationToken cancellationToken)
    {
        var ids = await messages.GetDueIdsAsync(channelKey, Now, SkipBatchSize, cancellationToken);

        foreach (var id in ids)
        {
            if (await messages.GetByIdAsync(id) is { } message)
                message.Status = DiscordOutboxStatus.Skipped;
        }

        await messages.SaveAsync(cancellationToken);

        if (isConfigured)
            logger.LogInformation("Skipped {Count} Discord messages: channel {ChannelKey} is off", ids.Count, channelKey);
        else
            logger.LogWarning("Skipped {Count} Discord messages: channel {ChannelKey} is not in the bot options", ids.Count, channelKey);
    }

    private async Task<bool> PostChannelAsync(string channelKey, string channelId, bool isForum, CancellationToken cancellationToken)
    {
        var available = rateLimiter.Available(channelId);
        if (available == 0)
            return true;

        foreach (var id in await messages.GetDueIdsAsync(channelKey, Now, available, cancellationToken))
        {
            if (await messages.GetByIdAsync(id) is not { } message)
                continue;

            var result = await PostAsync(message, channelId, isForum, cancellationToken);

            if (result.Outcome == PostOutcome.Unavailable)
                return false;
            if (result.Outcome == PostOutcome.RateLimited)
                return true;
        }

        return true;
    }

    private async Task<PostResult> PostAsync(DiscordOutboxMessage message, string channelId, bool isForum, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var mayBePosted = message.Attempts > 0;

        message.Attempts++;
        message.NextAttemptAt = Now + RetryRules.DelayAfter(message.Attempts, TimeSpan.FromSeconds(settings.FirstRetrySeconds), TimeSpan.FromSeconds(settings.MaxRetrySeconds));
        await messages.SaveAsync(cancellationToken);

        var result = mayBePosted
            ? await discord.FindPostedAsync(channelId, isForum, message, cancellationToken)
            : PostResult.NotFound;

        if (result.Outcome == PostOutcome.NotFound)
        {
            rateLimiter.Record(channelId);
            result = await discord.PostAsync(channelId, isForum, message, cancellationToken);
        }

        await SaveResultAsync(message, channelId, result);

        return result;
    }

    private async Task SaveResultAsync(DiscordOutboxMessage message, string channelId, PostResult result)
    {
        if (result.Outcome == PostOutcome.Posted)
        {
            message.Status = DiscordOutboxStatus.Sent;
            message.SentAt = Now;
            message.NextAttemptAt = null;
            message.LastError = null;
        }
        else
        {
            ApplyFailure(message, channelId, result);
        }

        await messages.SaveAsync(CancellationToken.None);
    }

    private void ApplyFailure(DiscordOutboxMessage message, string channelId, PostResult result)
    {
        var error = result.Error ?? result.Outcome.ToString();
        message.LastError = error.Length > FieldLimits.DiscordErrorMaxLength ? error[..FieldLimits.DiscordErrorMaxLength] : error;

        if (result.Outcome == PostOutcome.RateLimited)
        {
            var wait = result.RetryAfter ?? TimeSpan.FromSeconds(options.Value.FirstRetrySeconds);
            message.Attempts--;
            message.NextAttemptAt = Now + wait;
            rateLimiter.Pause(channelId, wait);
            logger.LogWarning("Discord rate limit on channel {ChannelKey}, waiting {Seconds} seconds", message.ChannelKey, wait.TotalSeconds);
            return;
        }

        if (message.Attempts >= options.Value.MaxAttempts)
        {
            message.Status = DiscordOutboxStatus.Failed;
            message.NextAttemptAt = null;
            logger.LogError("Discord message {Id} ({Type}) failed after {Attempts} attempts: {Error}", message.Id, message.Type, message.Attempts, message.LastError);
            return;
        }

        logger.LogWarning("Discord message {Id} ({Type}) failed, attempt {Attempts} of {MaxAttempts}: {Error}", message.Id, message.Type, message.Attempts, options.Value.MaxAttempts, message.LastError);
    }
}
