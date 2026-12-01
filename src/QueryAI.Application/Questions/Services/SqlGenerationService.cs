using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Application.Abstractions.Ai.Interfaces;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Application.Questions.Models;
using QueryAI.Application.Questions.Policies;
using QueryAI.Application.Questions.Settings;
using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Errors;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Questions.Services;

public sealed class SqlGenerationService(IAiChatClient chat, QuestionLimitSettings limits)
{
    public async Task<GenerationResult> GenerateAsync(
        GenerationInput input, GenerationProgress progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(progress);

        if (StructureContext.TableList(input.Question, input.Objects).Length > limits.MaxContextCharacters)
        {
            return Failed(QuestionStatus.Refused, QuestionFailureCode.StructureTooLarge, progress);
        }

        var list = StructureContext.TableList(input.Question, input.Objects, input.History);
        try
        {
            var (tables, failure) = await SelectTablesAsync(input, list, progress, cancellationToken);
            if (failure is not null)
            {
                return failure;
            }

            if (tables.Count > 0)
            {
                return await AnswerAsync(input, tables, progress, cancellationToken);
            }

            return input.FromChat
                ? OffTopic(progress)
                : new GenerationResult(QuestionOutcome.Unanswerable(
                    QuestionErrors.NothingDescribed, progress.Usage, progress.ToolRounds));
        }
        catch (AiProviderException ex)
        {
            progress.Add(ex.Usage);
            return new GenerationResult(
                QuestionOutcome.Failed(ex.Status, ex.FailureCode, progress.Usage, progress.ToolRounds),
                ex.RetryAfter);
        }
    }

    private async Task<(IReadOnlyList<ScopeObject> Tables, GenerationResult? Failure)> SelectTablesAsync(
        GenerationInput input, string list, GenerationProgress progress, CancellationToken cancellationToken)
    {
        var available = input.Objects
            .GroupBy(o => o.FullName, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var described = new Dictionary<string, ScopeObject>(StringComparer.Ordinal);
        List<AiMessage> messages = [
            AiMessage.System(QuestionInstructions.Selection(input.FromChat, input.History is { Count: > 0 })),
            AiMessage.User(list),
        ];
        var describedCharacters = 0;

        for (var round = 0; round < limits.MaxToolRounds; round++)
        {
            var completion = await CompleteAsync(
                input, messages, [DescribeTablesTool.Definition], round == 0 ? DescribeTablesTool.Name : null, null,
                progress, cancellationToken);
            if (completion.ToolCalls.Count == 0)
            {
                return round == 0 ? Unexpected(progress) : (described.Values.ToList(), null);
            }

            progress.CountRound();
            messages.Add(AiMessage.Assistant(completion.Content, completion.ToolCalls));
            foreach (var call in completion.ToolCalls)
            {
                var names = call.Name == DescribeTablesTool.Name ? DescribeTablesTool.ReadNames(call.Arguments) : null;
                if (names is null)
                {
                    return Unexpected(progress);
                }

                var found = new List<ScopeObject>();
                var unavailable = new List<string>();
                foreach (var name in names.Distinct(StringComparer.Ordinal))
                {
                    if (available.TryGetValue(name, out var table))
                    {
                        found.Add(table);
                        described[name] = table;
                    }
                    else
                    {
                        unavailable.Add(name);
                    }
                }

                var reply = StructureContext.Descriptions(found, unavailable);
                describedCharacters += reply.Length;
                if (describedCharacters > limits.MaxContextCharacters)
                {
                    return ([], Failed(QuestionStatus.Refused, QuestionFailureCode.StructureTooLarge, progress));
                }

                messages.Add(AiMessage.Tool(call.Id, reply));
            }
        }

        return (described.Values.ToList(), null);
    }

    private async Task<GenerationResult> AnswerAsync(
        GenerationInput input,
        IReadOnlyList<ScopeObject> tables,
        GenerationProgress progress,
        CancellationToken cancellationToken)
    {
        List<AiMessage> messages =
        [
            AiMessage.System(
                QuestionInstructions.Answer(
                    input.DialectRules,
                    input.StructuredOutput,
                    input.FromChat,
                    input.History is { Count: > 0 })),
            AiMessage.User(StructureContext.AnswerInput(input.Question, tables, input.History)),
        ];
        var schema = input.FromChat ? SqlAnswerSchema.ChatDefinition : SqlAnswerSchema.Definition;
        var completion = await CompleteAsync(
            input, messages, [], null, input.StructuredOutput ? schema : null, progress, cancellationToken);

        var answer = completion.ToolCalls.Count == 0
            ? SqlAnswerSchema.Read(
                completion.Content, allowFence: !input.StructuredOutput, allowOffTopic: input.FromChat)
            : null;
        return answer switch
        {
            { OffTopic: true } => OffTopic(progress),
            { Sql: { } sql } => new GenerationResult(
                QuestionOutcome.Answered(sql, progress.Usage, progress.ToolRounds)),
            { Explanation: { } explanation } => new GenerationResult(
                QuestionOutcome.Unanswerable(explanation, progress.Usage, progress.ToolRounds)),
            _ => Failed(QuestionStatus.InvalidResponse, QuestionFailureCode.UnexpectedFormat, progress),
        };
    }

    private async Task<AiCompletion> CompleteAsync(
        GenerationInput input,
        IReadOnlyList<AiMessage> messages,
        IReadOnlyList<AiToolDefinition> tools,
        string? requiredTool,
        AiResponseSchema? schema,
        GenerationProgress progress,
        CancellationToken cancellationToken)
    {
        var request = new AiChatRequest(
            input.ModelId, messages, tools, requiredTool, schema, limits.MaxOutputTokens);
        var completion = await chat.CompleteAsync(request, cancellationToken);
        progress.Add(completion.Usage);
        return completion;
    }

    private static GenerationResult OffTopic(GenerationProgress progress) => new(
        QuestionOutcome.Unanswerable(QuestionErrors.OffTopic, progress.Usage, progress.ToolRounds),
        OffTopic: true);

    private static (IReadOnlyList<ScopeObject> Tables, GenerationResult? Failure) Unexpected(
        GenerationProgress progress) =>
        ([], Failed(QuestionStatus.InvalidResponse, QuestionFailureCode.UnexpectedFormat, progress));

    private static GenerationResult Failed(
        QuestionStatus status, QuestionFailureCode code, GenerationProgress progress) =>
        new(QuestionOutcome.Failed(status, code, progress.Usage, progress.ToolRounds));
}
