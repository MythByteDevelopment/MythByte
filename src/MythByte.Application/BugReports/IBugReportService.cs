using MythByte.Shared.BugReports;

namespace MythByte.Application.BugReports;

public interface IBugReportService
{
    Task CreateAsync(Guid userId, string username, CreateBugReportRequest request);
}
