using System.Diagnostics.Metrics;
using QueryAI.Domain.Questions.Entities;
using QueryAI.Domain.Questions.Enums;

namespace QueryAI.Application.Questions.Services;

public sealed class QuestionMetrics : IDisposable
{
    public const string MeterName = "QueryAI.Ai";

    private readonly Meter _meter = new(MeterName);
    private readonly Histogram<double> _duration;
    private readonly Counter<long> _inputTokens;
    private readonly Counter<long> _outputTokens;
    private readonly Counter<double> _cost;
    private readonly Counter<long> _failures;

    public QuestionMetrics()
    {
        _duration = _meter.CreateHistogram<double>("queryai.ai.duration", "ms");
        _inputTokens = _meter.CreateCounter<long>("queryai.ai.input_tokens");
        _outputTokens = _meter.CreateCounter<long>("queryai.ai.output_tokens");
        _cost = _meter.CreateCounter<double>("queryai.ai.cost");
        _failures = _meter.CreateCounter<long>("queryai.ai.failures");
    }

    public void Record(QuestionRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var model = new KeyValuePair<string, object?>("model", record.ModelId ?? "none");
        var status = new KeyValuePair<string, object?>("status", record.Status.ToString());

        _duration.Record(record.DurationMs ?? 0, model, status);
        _inputTokens.Add(record.InputTokens, model);
        _outputTokens.Add(record.OutputTokens, model);
        _cost.Add((double)record.Cost, model);
        if (record.Status is QuestionStatus.ProviderFailed or QuestionStatus.InvalidResponse
            or QuestionStatus.TimedOut)
        {
            _failures.Add(1, model, status);
        }
    }

    public void Dispose() => _meter.Dispose();
}
