using Microsoft.Extensions.Logging;
using MythByte.Application.Discord;
using MythByte.Shared.BugReports;
using MythByte.Shared.Localization;

namespace MythByte.Application.BugReports;

public class BugReportService(IDiscordOutbox outbox, IBugReportLimiter limiter, ILogger<BugReportService> logger) : IBugReportService
{
    public async Task CreateAsync(Guid userId, string username, CreateBugReportRequest request)
    {
        request.Validate();

        if (!limiter.TryReserve(userId, out var wait))
            throw TextErrors.TooManyRequests(BugReportMessages.TooSoon((int)Math.Ceiling(wait.TotalMinutes)));

        try
        {
            await outbox.AddAsync(request.ToDiscordMessage(username));
        }
        catch
        {
            limiter.Release(userId);
            throw;
        }

        logger.LogInformation("Bug report {Title} saved for account {UserId}", request.Title.Trim(), userId);
    }
}
