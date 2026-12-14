using System.Diagnostics;
using DevOpsAI.Rag.Api.Contracts;
using DevOpsAI.Rag.Api.Observability;
using DevOpsAI.Rag.Application.Chat;
using DevOpsAI.Rag.Application.Configuration;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace DevOpsAI.Rag.Api.Endpoints;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapPost("/api/chat", QueryAsync)
            .WithName("AskRunbookQuestion")
            .WithSummary("Ask a grounded question about indexed runbooks")
            .WithDescription(
                "Returns status 'answered' with sufficient evidence or 'insufficient_evidence' without unsupported facts.")
            .Accepts<ChatQueryRequest>("application/json")
            .Produces<ChatQueryResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status503ServiceUnavailable)
            .Produces<ApiErrorResponse>(StatusCodes.Status500InternalServerError);

        return endpoints;
    }

    private static async Task<Results<
        JsonHttpResult<ChatQueryResponse>,
        JsonHttpResult<ApiErrorResponse>>> QueryAsync(
        HttpContext context,
        ChatQueryRequest? request,
        AskRunbookQuestion askQuestion,
        IOptions<RunbookChatOptions> chatOptions,
        RagApiObservability observability,
        CancellationToken cancellationToken)
    {
        var startedTimestamp = Stopwatch.GetTimestamp();
        if (request is null || string.IsNullOrWhiteSpace(request.Question))
        {
            return Error(
                context,
                "INVALID_REQUEST",
                "A non-empty question is required.",
                StatusCodes.Status400BadRequest);
        }

        if (request.Question.Length > chatOptions.Value.MaxQuestionCharacters)
        {
            return Error(
                context,
                "INVALID_REQUEST",
                $"The question exceeds the maximum length of {chatOptions.Value.MaxQuestionCharacters} characters.",
                StatusCodes.Status400BadRequest);
        }

        var result = await askQuestion
            .ExecuteAsync(request.Question, cancellationToken)
            .ConfigureAwait(false);
        var (status, evidenceAssessment) = result.Status switch
        {
            RunbookAnswerStatus.Answered => ("answered", "sufficient"),
            RunbookAnswerStatus.InsufficientEvidence => ("insufficient_evidence", "insufficient"),
            _ => throw new InvalidOperationException("The runbook answer status is unsupported.")
        };
        var citations = result.Citations
            .Select(citation => new ChatCitationResponse(
                citation.DocumentId,
                citation.DocumentVersion,
                citation.ChunkId,
                citation.Heading,
                citation.StartLine,
                citation.EndLine))
            .ToArray();
        var traceId = GetTraceId(context);
        observability.RecordChatOutcome(
            status,
            citations.Length,
            Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds,
            traceId);

        return TypedResults.Json(
            new ChatQueryResponse(
                status,
                evidenceAssessment,
                result.Answer,
                citations,
                traceId),
            statusCode: StatusCodes.Status200OK);
    }

    private static JsonHttpResult<ApiErrorResponse> Error(
        HttpContext context,
        string code,
        string message,
        int statusCode)
    {
        return TypedResults.Json(
            new ApiErrorResponse(code, message, GetTraceId(context)),
            statusCode: statusCode);
    }

    private static string GetTraceId(HttpContext context)
    {
        return Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    }
}
