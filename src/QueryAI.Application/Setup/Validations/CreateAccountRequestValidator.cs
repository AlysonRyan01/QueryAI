using FluentValidation;
using QueryAI.Application.Common.Validations;
using QueryAI.Application.Setup.Requests;

namespace QueryAI.Application.Setup.Validations;

internal sealed class CreateAccountRequestValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        RuleFor(r => r.Name).UserName();
        RuleFor(r => r.Email).UserEmail();
        RuleFor(r => r.Password).PasswordPolicy();
        RuleFor(r => r.PasswordConfirmation)
            .Equal(r => r.Password).WithMessage("A confirmação deve ser igual à senha.");
    }
}
