using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Users.Errors;

namespace QueryAI.Domain.Users.Policies;

public static class PasswordPolicy
{
    public const int MaxLength = 128;

    public static Result Validate(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return UserErrors.InvalidPassword("Informe a senha.");
        }

        if (password.Length > MaxLength)
        {
            return UserErrors.InvalidPassword($"A senha deve ter no máximo {MaxLength} caracteres.");
        }

        return Result.Success();
    }
}
