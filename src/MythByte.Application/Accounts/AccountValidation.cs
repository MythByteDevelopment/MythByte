using MythByte.Shared.Accounts;
using MythByte.Shared.Validation;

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
            throw new ArgumentException(problem);
    }

    public static void Validate(this LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Login))
            throw new ArgumentException("Username or email is required.");
        if (request.Login.Trim().Length > FieldLimits.EmailMaxLength)
            throw new ArgumentException($"Username or email can be at most {FieldLimits.EmailMaxLength} characters.");
        if (string.IsNullOrEmpty(request.Password))
            throw new ArgumentException("Password is required.");
    }
}
