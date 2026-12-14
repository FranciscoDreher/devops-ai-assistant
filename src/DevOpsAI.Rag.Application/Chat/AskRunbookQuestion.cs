using DevOpsAI.Rag.Application.Ports;

namespace DevOpsAI.Rag.Application.Chat;

public sealed class AskRunbookQuestion
{
    private readonly ITextEmbeddingGenerator _embeddingGenerator;
    private readonly IRunbookKnowledgeIndex _knowledgeIndex;
    private readonly GenerateRunbookAnswer _answerGenerator;

    public AskRunbookQuestion(
        ITextEmbeddingGenerator embeddingGenerator,
        IRunbookKnowledgeIndex knowledgeIndex,
        GenerateRunbookAnswer answerGenerator)
    {
        ArgumentNullException.ThrowIfNull(embeddingGenerator);
        ArgumentNullException.ThrowIfNull(knowledgeIndex);
        ArgumentNullException.ThrowIfNull(answerGenerator);

        _embeddingGenerator = embeddingGenerator;
        _knowledgeIndex = knowledgeIndex;
        _answerGenerator = answerGenerator;
    }

    public async Task<RunbookAnswerResult> ExecuteAsync(
        string question,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        cancellationToken.ThrowIfCancellationRequested();

        var embedding = await _embeddingGenerator
            .GenerateEmbeddingAsync(question, cancellationToken)
            .ConfigureAwait(false);
        var retrieval = await _knowledgeIndex
            .SearchAsync(_embeddingGenerator.ModelId, embedding, cancellationToken)
            .ConfigureAwait(false);

        return await _answerGenerator
            .ExecuteAsync(question, retrieval, cancellationToken)
            .ConfigureAwait(false);
    }
}
