using FluentValidation;
using QueryAI.Application.AiModels.Requests;
using QueryAI.Domain.AiModels.Entities;

namespace QueryAI.Application.AiModels.Validations;

internal sealed class AddAiModelRequestValidator : AbstractValidator<AddAiModelRequest>
{
    public AddAiModelRequestValidator()
    {
        RuleFor(r => r.ModelId)
            .NotEmpty().WithMessage("Informe o identificador do modelo.")
            .MaximumLength(AiModel.ModelIdMaxLength)
            .WithMessage($"O identificador deve ter no máximo {AiModel.ModelIdMaxLength} caracteres.");
    }
}
