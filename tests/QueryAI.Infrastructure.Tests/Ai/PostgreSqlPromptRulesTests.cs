using QueryAI.Domain.Connections.Enums;
using QueryAI.Infrastructure.Databases.Services;

namespace QueryAI.Infrastructure.Tests.Ai;

public sealed class PostgreSqlPromptRulesTests
{
    [Fact]
    public void The_rules_describe_what_the_validator_accepts()
    {
        var rules = new PostgreSqlPromptRules();

        rules.Kind.ShouldBe(DatabaseKind.PostgreSql);
        foreach (var expected in new[] { "PostgreSQL", "single SELECT", "schema.table", "alias", "SELECT *", "double quotes", "functions" })
        {
            rules.Text.ShouldContain(expected, Case.Insensitive);
        }
    }
}
