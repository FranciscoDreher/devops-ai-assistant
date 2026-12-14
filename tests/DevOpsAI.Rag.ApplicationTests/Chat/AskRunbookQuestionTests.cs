using DevOpsAI.Rag.Application.Chat;
using DevOpsAI.Rag.Application.Configuration;
using DevOpsAI.Rag.Application.Ports;
using DevOpsAI.Rag.Domain.Chat;
using DevOpsAI.Rag.Domain.Documents;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace DevOpsAI.Rag.ApplicationTests.Chat;

public sealed class AskRunbookQuestionTests
{
    private static readonly float[] TestEmbedding = [1f, 0f];
    private static readonly DateTimeOffset CreatedAtUtc =
        new(2026, 12, 14, 11, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ExecuteAsyncWhenEvidenceIsSufficientReturnsGroundedAnswer()
    {
        var question = "How do I recover the cache?";
        var candidate = CreateCandidate("chunk-recovery", "Restart the cache service.", 0.94);
        var retrieval = new RunbookRetrievalResult(
            [candidate],
            RunbookEvidenceSufficiency.Sufficient);
        var embeddingGenerator = Substitute.For<ITextEmbeddingGenerator>();
        embeddingGenerator.ModelId.Returns("offline-test-model");
        embeddingGenerator.GenerateEmbeddingAsync(question, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ReadOnlyMemory<float>>(TestEmbedding));
        var knowledgeIndex = Substitute.For<IRunbookKnowledgeIndex>();
        knowledgeIndex.SearchAsync(
            "offline-test-model",
            Arg.Any<ReadOnlyMemory<float>>(),
            Arg.Any<CancellationToken>())
            .Returns(retrieval);
        var promptProvider = Substitute.For<IRunbookPromptProvider>();
        promptProvider.GetPromptAsync(Arg.Any<CancellationToken>())
            .Returns(new RunbookPromptInstructions("Ground answers.", "Return JSON."));
        var answerGenerator = Substitute.For<IRunbookAnswerGenerator>();
        answerGenerator.GenerateAsync(Arg.Any<RunbookAnswerPrompt>(), Arg.Any<CancellationToken>())
            .Returns(new GeneratedRunbookAnswer(
                RunbookAnswerStatus.Answered,
                "Restart the cache service.",
                ["chunk-recovery"]));
        var useCase = new AskRunbookQuestion(
            embeddingGenerator,
            knowledgeIndex,
            new GenerateRunbookAnswer(promptProvider, answerGenerator),
            Options.Create(new RunbookChatOptions()));

        var result = await useCase.ExecuteAsync(question, CancellationToken.None);

        Assert.Equal(RunbookAnswerStatus.Answered, result.Status);
        Assert.Equal("Restart the cache service.", result.Answer);
        Assert.Equal("chunk-recovery", Assert.Single(result.Citations).ChunkId);
        await knowledgeIndex.Received(1).SearchAsync(
            "offline-test-model",
            Arg.Any<ReadOnlyMemory<float>>(),
            Arg.Any<CancellationToken>());
        await answerGenerator.Received(1).GenerateAsync(
            Arg.Any<RunbookAnswerPrompt>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsyncWhenEvidenceIsInsufficientAbstainsWithoutGenerating()
    {
        var question = "How do I recover an unknown service?";
        var embeddingGenerator = Substitute.For<ITextEmbeddingGenerator>();
        embeddingGenerator.ModelId.Returns("offline-test-model");
        embeddingGenerator.GenerateEmbeddingAsync(question, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ReadOnlyMemory<float>>(TestEmbedding));
        var knowledgeIndex = Substitute.For<IRunbookKnowledgeIndex>();
        knowledgeIndex.SearchAsync(
            "offline-test-model",
            Arg.Any<ReadOnlyMemory<float>>(),
            Arg.Any<CancellationToken>())
            .Returns(new RunbookRetrievalResult(
                [],
                RunbookEvidenceSufficiency.Insufficient));
        var promptProvider = Substitute.For<IRunbookPromptProvider>();
        var answerGenerator = Substitute.For<IRunbookAnswerGenerator>();
        var useCase = new AskRunbookQuestion(
            embeddingGenerator,
            knowledgeIndex,
            new GenerateRunbookAnswer(promptProvider, answerGenerator),
            Options.Create(new RunbookChatOptions()));

        var result = await useCase.ExecuteAsync(question, CancellationToken.None);

        Assert.Equal(RunbookAnswerStatus.InsufficientEvidence, result.Status);
        Assert.Empty(result.Citations);
        await promptProvider.DidNotReceive()
            .GetPromptAsync(Arg.Any<CancellationToken>());
        await answerGenerator.DidNotReceive()
            .GenerateAsync(Arg.Any<RunbookAnswerPrompt>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsyncWhenQuestionIsBlankRejectsBeforeCallingDependencies()
    {
        var embeddingGenerator = Substitute.For<ITextEmbeddingGenerator>();
        var knowledgeIndex = Substitute.For<IRunbookKnowledgeIndex>();
        var promptProvider = Substitute.For<IRunbookPromptProvider>();
        var answerGenerator = Substitute.For<IRunbookAnswerGenerator>();
        var useCase = new AskRunbookQuestion(
            embeddingGenerator,
            knowledgeIndex,
            new GenerateRunbookAnswer(promptProvider, answerGenerator),
            Options.Create(new RunbookChatOptions()));

        await Assert.ThrowsAsync<ArgumentException>(
            () => useCase.ExecuteAsync(" ", CancellationToken.None));

        await embeddingGenerator.DidNotReceive()
            .GenerateEmbeddingAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await knowledgeIndex.DidNotReceive()
            .SearchAsync(
                Arg.Any<string>(),
                Arg.Any<ReadOnlyMemory<float>>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsyncWhenQuestionExceedsConfiguredLimitRejectsBeforeCallingDependencies()
    {
        var embeddingGenerator = Substitute.For<ITextEmbeddingGenerator>();
        var knowledgeIndex = Substitute.For<IRunbookKnowledgeIndex>();
        var promptProvider = Substitute.For<IRunbookPromptProvider>();
        var answerGenerator = Substitute.For<IRunbookAnswerGenerator>();
        var useCase = new AskRunbookQuestion(
            embeddingGenerator,
            knowledgeIndex,
            new GenerateRunbookAnswer(promptProvider, answerGenerator),
            Options.Create(new RunbookChatOptions { MaxQuestionCharacters = 10 }));

        await Assert.ThrowsAsync<ArgumentException>(
            () => useCase.ExecuteAsync("12345678901", CancellationToken.None));

        await embeddingGenerator.DidNotReceive()
            .GenerateEmbeddingAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await knowledgeIndex.DidNotReceive()
            .SearchAsync(
                Arg.Any<string>(),
                Arg.Any<ReadOnlyMemory<float>>(),
                Arg.Any<CancellationToken>());
    }

    private static RetrievalCandidate CreateCandidate(string chunkId, string text, double score)
    {
        var document = KnowledgeDocument.Create(
            "cache-recovery",
            "cache-recovery.md",
            $"# Recovery\n{text}",
            CreatedAtUtc);
        var chunk = new DocumentChunk(chunkId, document, 0, text, "Recovery", 2, 2);
        return new RetrievalCandidate(chunk, score);
    }
}
