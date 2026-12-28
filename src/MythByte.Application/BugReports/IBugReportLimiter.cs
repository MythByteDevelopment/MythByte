namespace MythByte.Application.BugReports;

public interface IBugReportLimiter
{
    bool TryReserve(Guid userId, out TimeSpan wait);
    void Release(Guid userId);
}
