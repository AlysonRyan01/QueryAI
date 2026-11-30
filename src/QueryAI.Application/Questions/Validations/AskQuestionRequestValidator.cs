using FluentValidation;
using QueryAI.Application.Questions.Requests;
using QueryAI.Domain.Questions.Entities;

namespace QueryAI.Application.Questions.Validations;

internal sealed class AskQuestionRequestValidator : AbstractValidator<AskQuestionRequest>
{
    public AskQuestionRequestValidator()
    {
        RuleFor(r => r.Question)
            .NotEmpty().WithMessage("Escreva uma pergunta.")
            .MaximumLength(QuestionRecord.QuestionMaxLength)
            .WithMessage($"A pergunta deve ter no máximo {QuestionRecord.QuestionMaxLength} caracteres.");
    }
}
