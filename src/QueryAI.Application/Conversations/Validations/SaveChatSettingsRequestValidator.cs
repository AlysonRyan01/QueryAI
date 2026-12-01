using FluentValidation;
using QueryAI.Application.Conversations.Requests;

namespace QueryAI.Application.Conversations.Validations;

internal sealed class SaveChatSettingsRequestValidator : AbstractValidator<SaveChatSettingsRequest>
{
    public SaveChatSettingsRequestValidator()
    {
        RuleFor(r => r.ExplanationEnabled)
            .NotNull().WithMessage("Informe se a explicação deve ficar ligada.");
    }
}
