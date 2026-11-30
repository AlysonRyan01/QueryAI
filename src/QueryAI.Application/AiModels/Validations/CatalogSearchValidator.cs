using FluentValidation;
using QueryAI.Application.AiModels.Requests;

namespace QueryAI.Application.AiModels.Validations;

internal sealed class CatalogSearchValidator : AbstractValidator<CatalogSearchRequest>
{
    private const int MaxLength = 100;

    public CatalogSearchValidator()
    {
        RuleFor(r => r.Search)
            .MaximumLength(MaxLength).WithMessage($"A busca deve ter no máximo {MaxLength} caracteres.");
    }
}
