using Microsoft.Extensions.Logging;
using MythByte.Domain.Repositories;
using MythByte.Shared.Accounts;
using MythByte.Shared.Localization;

namespace MythByte.Application.Accounts;

public class AccountService(IUserRepository users, ILogger<AccountService> logger) : IAccountService
{
    public async Task<AccountResponse> SetRoleAsync(Guid adminId, string username, SetRoleRequest request)
    {
        request.Validate();

        var user = await users.GetByUsernameAsync(username.Trim());
        if (user is null || user.DeletedAt is not null)
            throw TextErrors.NotFound(AccountMessages.NotFound);
        if (user.Id == adminId)
            throw TextErrors.Invalid(AccountMessages.RoleOwn);

        user.Role = request.Role!.Value.ToUserRole();
        await users.UpdateAsync(user);
        logger.LogInformation("Role of account {UserId} set to {Role} by account {AdminId}", user.Id, user.Role, adminId);

        return user.ToAccountResponse();
    }
}
