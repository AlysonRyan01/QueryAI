using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Application.Abstractions.Databases.Interfaces;

public interface ISqlValidator
{
    DatabaseKind Kind { get; }

    ValidationResult Validate(string statement, ExecutionScope scope);
}
