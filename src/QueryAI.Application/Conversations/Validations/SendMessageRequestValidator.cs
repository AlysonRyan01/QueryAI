using FluentValidation;
using QueryAI.Application.Conversations.Requests;
using QueryAI.Domain.Questions.Entities;

namespace QueryAI.Application.Conversations.Validations;

internal sealed class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(r => r.Question)
            .NotEmpty().WithMessage("Escreva uma pergunta.")
            .MaximumLength(QuestionRecord.QuestionMaxLength)
            .WithMessage($"A pergunta deve ter no máximo {QuestionRecord.QuestionMaxLength} caracteres.");
    }
}
