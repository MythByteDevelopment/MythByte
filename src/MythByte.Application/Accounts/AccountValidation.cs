using MythByte.Shared.Accounts;
using MythByte.Shared.Localization;

namespace MythByte.Application.Accounts;

public static class AccountValidation
{
    public static void Validate(this RegisterRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problem = AccountRules.UsernameProblem(request.Username)
            ?? AccountRules.EmailProblem(request.Email)
            ?? AccountRules.PasswordProblem(request.Password);

        if (problem is not null)
            throw TextErrors.Invalid(problem);
    }

    public static void Validate(this LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Login))
            throw TextErrors.Invalid(AccountMessages.LoginRequired);
        if (string.IsNullOrEmpty(request.Password))
            throw TextErrors.Invalid(AccountMessages.PasswordRequired);
    }
}
