using System.Diagnostics.Metrics;
using QueryAI.Domain.Querying.Enums;

namespace QueryAI.Application.Querying.Services;

public sealed class QueryMetrics : IDisposable
{
    public const string MeterName = "QueryAI.Queries";

    private readonly Meter _meter = new(MeterName);
    private readonly Histogram<double> _duration;
    private readonly Counter<long> _rejections;
    private readonly Counter<long> _timeouts;

    public QueryMetrics()
    {
        _duration = _meter.CreateHistogram<double>("queryai.query.duration", "ms");
        _rejections = _meter.CreateCounter<long>("queryai.query.rejections");
        _timeouts = _meter.CreateCounter<long>("queryai.query.timeouts");
    }

    public void Record(ExecutionStatus status, TimeSpan duration)
    {
        _duration.Record(
            duration.TotalMilliseconds, new KeyValuePair<string, object?>("status", status.ToString()));
        if (status == ExecutionStatus.Rejected)
        {
            _rejections.Add(1);
        }

        if (status == ExecutionStatus.TimedOut)
        {
            _timeouts.Add(1);
        }
    }

    public void Dispose() => _meter.Dispose();
}
