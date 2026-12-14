using System.Diagnostics.Metrics;

namespace DevOpsAI.Rag.Api.Observability;

public sealed class RagApiObservability : IDisposable
{
    private const string MeterName = "DevOpsAI.Rag.Api";

    private static readonly Action<ILogger, string, string, int, double, string, Exception?> RequestCompleted =
        LoggerMessage.Define<string, string, int, double, string>(
            LogLevel.Information,
            new EventId(1, nameof(RequestCompleted)),
            "RAG API request completed. Method: {Method}. Endpoint: {Endpoint}. StatusCode: {StatusCode}. DurationMs: {DurationMs}. TraceId: {TraceId}");

    private static readonly Action<ILogger, string, int, double, string, Exception?> ChatCompleted =
        LoggerMessage.Define<string, int, double, string>(
            LogLevel.Information,
            new EventId(2, nameof(ChatCompleted)),
            "RAG chat completed. Status: {Status}. CitationCount: {CitationCount}. DurationMs: {DurationMs}. TraceId: {TraceId}");

    private readonly ILogger<RagApiObservability> _logger;
    private readonly Meter _meter;
    private readonly Counter<long> _requests;
    private readonly Histogram<double> _requestDuration;
    private readonly Counter<long> _chatOutcomes;
    private readonly Counter<long> _answersWithCitations;
    private readonly Counter<long> _insufficientEvidence;

    public RagApiObservability(ILogger<RagApiObservability> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        _logger = logger;
        _meter = new Meter(MeterName);
        _requests = _meter.CreateCounter<long>("rag.api.requests");
        _requestDuration = _meter.CreateHistogram<double>("rag.api.request.duration");
        _chatOutcomes = _meter.CreateCounter<long>("rag.chat.outcomes");
        _answersWithCitations = _meter.CreateCounter<long>("rag.chat.answers_with_citations");
        _insufficientEvidence = _meter.CreateCounter<long>("rag.chat.insufficient_evidence");
    }

    public void RecordRequestCompleted(
        string method,
        string endpoint,
        int statusCode,
        double elapsedMilliseconds,
        string traceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
        ArgumentOutOfRangeException.ThrowIfNegative(statusCode);
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedMilliseconds);
        ArgumentException.ThrowIfNullOrWhiteSpace(traceId);

        var outcome = statusCode switch
        {
            >= 200 and < 300 => "success",
            >= 400 and < 500 => "client_error",
            >= 500 => "server_error",
            _ => "other"
        };
        var tags = new[]
        {
            new KeyValuePair<string, object?>("method", method),
            new KeyValuePair<string, object?>("endpoint", endpoint),
            new KeyValuePair<string, object?>("status_code", statusCode),
            new KeyValuePair<string, object?>("outcome", outcome)
        };

        _requests.Add(1, tags);
        _requestDuration.Record(elapsedMilliseconds, tags);
        RequestCompleted(_logger, method, endpoint, statusCode, elapsedMilliseconds, traceId, null);
    }

    public void RecordChatOutcome(
        string status,
        int citationCount,
        double elapsedMilliseconds,
        string traceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(status);
        ArgumentOutOfRangeException.ThrowIfNegative(citationCount);
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedMilliseconds);
        ArgumentException.ThrowIfNullOrWhiteSpace(traceId);

        var hasCitations = citationCount > 0;
        _chatOutcomes.Add(
            1,
            new KeyValuePair<string, object?>("status", status),
            new KeyValuePair<string, object?>("has_citations", hasCitations));

        if (hasCitations)
        {
            _answersWithCitations.Add(1);
        }

        if (status == "insufficient_evidence")
        {
            _insufficientEvidence.Add(1);
        }

        ChatCompleted(_logger, status, citationCount, elapsedMilliseconds, traceId, null);
    }

    public void Dispose()
    {
        _meter.Dispose();
    }
}
