using MythByte.Shared.Accounts;

namespace MythByte.Application.Accounts;

public interface IAccountService
{
    Task<AccountResponse> SetRoleAsync(Guid adminId, string username, SetRoleRequest request);
}
