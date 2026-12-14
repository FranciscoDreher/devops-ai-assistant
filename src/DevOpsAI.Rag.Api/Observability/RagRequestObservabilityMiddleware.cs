using System.Diagnostics;
using DevOpsAI.Rag.Api.Observability;
using Microsoft.AspNetCore.Routing;

namespace DevOpsAI.Rag.Api.Observability;

public sealed class RagRequestObservabilityMiddleware(
    RequestDelegate next,
    RagApiObservability observability)
{
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var startedTimestamp = Stopwatch.GetTimestamp();
        try
        {
            await next(context).ConfigureAwait(false);
        }
        finally
        {
            var elapsedMilliseconds = Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds;
            var endpoint = (context.GetEndpoint() as RouteEndpoint)?
                .RoutePattern
                .RawText ?? "unknown";
            var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
            observability.RecordRequestCompleted(
                context.Request.Method,
                endpoint,
                context.Response.StatusCode,
                elapsedMilliseconds,
                traceId);
        }
    }
}
