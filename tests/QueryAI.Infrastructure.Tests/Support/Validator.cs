using QueryAI.Domain.Querying.Models;
using QueryAI.Infrastructure.Databases.Services;

namespace QueryAI.Infrastructure.Tests.Support;

internal static class Validator
{
    public static ValidationResult Validate(string statement, params string[] blocked) =>
        new PostgreSqlSqlValidator().Validate(statement, SampleScope.Create(blocked));
}
