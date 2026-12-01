using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Application.Abstractions.Ai.Interfaces;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Application.Conversations.Models;
using QueryAI.Application.Conversations.Policies;
using QueryAI.Application.Questions.Settings;
using QueryAI.Domain.Conversations.Enums;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Errors;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Conversations.Services;

public sealed class ExplanationService(IAiChatClient chat, QuestionLimitSettings limits)
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    internal TimeSpan Timeout { get; init; } = DefaultTimeout;

    public async Task<ExplanationResult> ExplainAsync(
        ExplanationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Rows.Count == 0)
        {
            return Without(ExplanationStatus.NoRows, ChatMessages.NoRows, QuestionUsage.None);
        }

        var (content, rows) = ExplanationInput.Build(request.Question, request.Sql, request.Columns, request.Rows);
        if (rows == 0)
        {
            return Without(ExplanationStatus.Unavailable, ChatMessages.TooLargeToExplain, QuestionUsage.None);
        }

        var partial = rows < request.Rows.Count || request.Truncated;
        var call = new AiChatRequest(
            request.ModelId,
            [
                AiMessage.System(ExplanationInstructions.For(partial, request.StructuredOutput)),
                AiMessage.User(content),
            ],
            [],
            null,
            request.StructuredOutput ? ExplanationSchema.Definition : null,
            limits.MaxOutputTokens);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Timeout);
        try
        {
            var completion = await chat.CompleteAsync(call, deadline.Token);
            var text = completion.ToolCalls.Count == 0
                ? ExplanationSchema.Read(completion.Content, allowFence: !request.StructuredOutput)
                : null;

            return text is null
                ? Failed(QuestionErrors.MessageFor(QuestionFailureCode.UnexpectedFormat), completion.Usage)
                : new ExplanationResult(
                    ExplanationStatus.Generated,
                    text,
                    rows,
                    partial,
                    partial ? ChatMessages.PartialExplanation(rows) : null,
                    completion.Usage);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failed(QuestionErrors.TimedOut, QuestionUsage.None);
        }
        catch (AiProviderException ex)
        {
            var reason = ex.FailureCode is { } code ? QuestionErrors.MessageFor(code) : QuestionErrors.TimedOut;
            return Failed(reason, ex.Usage);
        }
    }

    private static ExplanationResult Failed(string reason, QuestionUsage usage) =>
        Without(ExplanationStatus.Unavailable, $"{ChatMessages.ExplanationFailed} {reason}", usage);

    private static ExplanationResult Without(ExplanationStatus status, string message, QuestionUsage usage) =>
        new(status, null, null, false, message, usage);
}
