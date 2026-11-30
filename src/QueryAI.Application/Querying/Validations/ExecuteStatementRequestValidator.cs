using FluentValidation;
using QueryAI.Application.Querying.Requests;
using QueryAI.Domain.Querying.Entities;

namespace QueryAI.Application.Querying.Validations;

internal sealed class ExecuteStatementRequestValidator : AbstractValidator<ExecuteStatementRequest>
{
    public ExecuteStatementRequestValidator()
    {
        RuleFor(r => r.Statement)
            .NotEmpty().WithMessage("Escreva uma consulta.")
            .MaximumLength(QueryRecord.StatementMaxLength)
            .WithMessage($"A consulta deve ter no máximo {QueryRecord.StatementMaxLength} caracteres.");
    }
}
