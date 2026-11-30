using FluentValidation;
using QueryAI.Domain.Connections.Entities;

namespace QueryAI.Application.Connections.Validations;

internal static class ConnectionValidationRules
{
    public static IRuleBuilderOptions<T, string?> ConnectionName<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(name => name is not null
                && name.Trim().Length is >= DatabaseConnection.NameMinLength and <= DatabaseConnection.NameMaxLength)
            .WithMessage(
                $"O nome deve ter entre {DatabaseConnection.NameMinLength} e {DatabaseConnection.NameMaxLength} caracteres.");

    public static IRuleBuilderOptions<T, string?> Host<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(DatabaseConnection.IsValidHost)
            .WithMessage(
                $"Informe um endereço com até {DatabaseConnection.HostMaxLength} caracteres, usando letras, números, ponto, hífen, sublinhado ou dois-pontos.");

    public static IRuleBuilderOptions<T, string?> RequiredText<T>(
        this IRuleBuilder<T, string?> rule, string requiredMessage, int maxLength) =>
        rule.NotEmpty().WithMessage(requiredMessage)
            .MaximumLength(maxLength).WithMessage($"Use no máximo {maxLength} caracteres.");

    public static IRuleBuilderOptions<T, string?> ConnectionPassword<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(password => password is { Length: > 0 and <= DatabaseConnection.PasswordMaxLength })
            .WithMessage($"Informe a senha, com até {DatabaseConnection.PasswordMaxLength} caracteres.");
}
