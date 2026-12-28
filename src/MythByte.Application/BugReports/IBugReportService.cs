using MythByte.Shared.BugReports;

namespace MythByte.Application.BugReports;

public interface IBugReportService
{
    Task CreateAsync(Guid userId, CreateBugReportRequest request);
}
