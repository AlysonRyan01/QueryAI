using FluentValidation;
using QueryAI.Application.Connections.Requests;
using QueryAI.Domain.Connections.Entities;

namespace QueryAI.Application.Connections.Validations;

internal sealed class ConnectionAccessRequestValidator : AbstractValidator<ConnectionAccessRequest>
{
    public ConnectionAccessRequestValidator()
    {
        RuleFor(r => r.Kind).Must(kind => kind is { } value && Enum.IsDefined(value))
            .WithMessage("Escolha o tipo de banco.");
        RuleFor(r => r.Host).Host();
        RuleFor(r => r.Port)
            .Must(port => port is >= DatabaseConnection.PortMin and <= DatabaseConnection.PortMax)
            .WithMessage($"A porta deve estar entre {DatabaseConnection.PortMin} e {DatabaseConnection.PortMax}.");
        RuleFor(r => r.Database)
            .RequiredText("Informe o nome do banco.", DatabaseConnection.DatabaseNameMaxLength);
        RuleFor(r => r.Username)
            .RequiredText("Informe o usuário do banco.", DatabaseConnection.UsernameMaxLength);
        RuleFor(r => r.Password).ConnectionPassword();
        RuleFor(r => r.UseEncryption).NotNull().WithMessage("Informe se a conexão é criptografada.");
    }
}
