namespace DevOpsAI.Rag.Api.Contracts;

public sealed record ChatQueryResponse(
    string Status,
    string EvidenceAssessment,
    string Answer,
    IReadOnlyList<ChatCitationResponse> Citations,
    string TraceId);
