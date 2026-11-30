using FluentValidation;
using QueryAI.Application.Connections.Requests;
using QueryAI.Domain.Connections.Entities;

namespace QueryAI.Application.Connections.Validations;

internal sealed class SaveConnectionRequestValidator : AbstractValidator<SaveConnectionRequest>
{
    public SaveConnectionRequestValidator()
    {
        RuleFor(r => r.Name).ConnectionName();
        RuleFor(r => r.Description)
            .MaximumLength(DatabaseConnection.DescriptionMaxLength)
            .WithMessage($"A descrição deve ter no máximo {DatabaseConnection.DescriptionMaxLength} caracteres.");
        Include(new ConnectionAccessRequestValidator());
    }
}
