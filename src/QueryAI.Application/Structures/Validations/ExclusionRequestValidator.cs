using FluentValidation;
using QueryAI.Application.Structures.Requests;

namespace QueryAI.Application.Structures.Validations;

internal sealed class ExclusionRequestValidator : AbstractValidator<ExclusionRequest>
{
    public ExclusionRequestValidator()
    {
        RuleFor(r => r.IsExcluded).NotNull().WithMessage("Informe se o item está bloqueado.");
    }
}
