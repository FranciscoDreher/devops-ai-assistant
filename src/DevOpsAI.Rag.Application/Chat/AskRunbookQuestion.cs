using DevOpsAI.Rag.Application.Configuration;
using DevOpsAI.Rag.Application.Ports;
using Microsoft.Extensions.Options;

namespace DevOpsAI.Rag.Application.Chat;

public sealed class AskRunbookQuestion
{
    private readonly ITextEmbeddingGenerator _embeddingGenerator;
    private readonly IRunbookKnowledgeIndex _knowledgeIndex;
    private readonly GenerateRunbookAnswer _answerGenerator;
    private readonly int _maxQuestionCharacters;

    public AskRunbookQuestion(
        ITextEmbeddingGenerator embeddingGenerator,
        IRunbookKnowledgeIndex knowledgeIndex,
        GenerateRunbookAnswer answerGenerator,
        IOptions<RunbookChatOptions> chatOptions)
    {
        ArgumentNullException.ThrowIfNull(embeddingGenerator);
        ArgumentNullException.ThrowIfNull(knowledgeIndex);
        ArgumentNullException.ThrowIfNull(answerGenerator);
        ArgumentNullException.ThrowIfNull(chatOptions);

        chatOptions.Value.Validate();

        _embeddingGenerator = embeddingGenerator;
        _knowledgeIndex = knowledgeIndex;
        _answerGenerator = answerGenerator;
        _maxQuestionCharacters = chatOptions.Value.MaxQuestionCharacters;
    }

    public async Task<RunbookAnswerResult> ExecuteAsync(
        string question,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        if (question.Length > _maxQuestionCharacters)
        {
            throw new ArgumentException(
                $"The question exceeds the maximum length of {_maxQuestionCharacters} characters.",
                nameof(question));
        }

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
