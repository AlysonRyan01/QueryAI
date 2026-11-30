using Microsoft.Extensions.Options;
using QueryAI.Application.Questions.Settings;

namespace QueryAI.Api.Validations;

internal sealed class QuestionLimitSettingsValidator : IValidateOptions<QuestionLimitSettings>
{
    public ValidateOptionsResult Validate(string? name, QuestionLimitSettings options)
    {
        var failures = new List<string>();
        if (options.QuestionsPerMinute < 1)
        {
            failures.Add("A variável de ambiente QUERYAI_AI_QUESTIONS_PER_MINUTE deve ser maior que zero.");
        }

        if (options.QuestionsPerDay < 1)
        {
            failures.Add("A variável de ambiente QUERYAI_AI_QUESTIONS_PER_DAY deve ser maior que zero.");
        }

        if (options.MaxContextCharacters is < 1_000 or > 500_000)
        {
            failures.Add("A variável de ambiente QUERYAI_AI_MAX_CONTEXT_CHARS deve estar entre 1000 e 500000.");
        }

        if (options.MaxOutputTokens is < 256 or > 100_000)
        {
            failures.Add("A variável de ambiente QUERYAI_AI_MAX_OUTPUT_TOKENS deve estar entre 256 e 100000.");
        }

        if (options.MaxToolRounds is < 1 or > 10)
        {
            failures.Add("A variável de ambiente QUERYAI_AI_MAX_TOOL_ROUNDS deve estar entre 1 e 10.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
