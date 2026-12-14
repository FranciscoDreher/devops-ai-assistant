namespace DevOpsAI.Rag.Api.Contracts;

public sealed record ChatCitationResponse(
    string DocumentId,
    int DocumentVersion,
    string ChunkId,
    string? Heading,
    int StartLine,
    int EndLine);
