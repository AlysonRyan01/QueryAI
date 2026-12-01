using FluentValidation;
using QueryAI.Application.Conversations.Requests;
using QueryAI.Domain.Questions.Entities;

namespace QueryAI.Application.Conversations.Validations;

internal sealed class StartConversationRequestValidator : AbstractValidator<StartConversationRequest>
{
    public StartConversationRequestValidator()
    {
        RuleFor(r => r.Question)
            .NotEmpty().WithMessage("Escreva uma pergunta.")
            .MaximumLength(QuestionRecord.QuestionMaxLength)
            .WithMessage($"A pergunta deve ter no máximo {QuestionRecord.QuestionMaxLength} caracteres.");
    }
}
