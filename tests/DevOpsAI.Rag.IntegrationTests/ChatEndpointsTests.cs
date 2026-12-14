using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DevOpsAI.Rag.Api.Contracts;
using DevOpsAI.Rag.Application.Chat;
using DevOpsAI.Rag.Application.Configuration;
using DevOpsAI.Rag.Application.Ports;
using DevOpsAI.Rag.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DevOpsAI.Rag.IntegrationTests;

public sealed class ChatEndpointsTests
{
    [Fact]
    public async Task PostChatWhenEvidenceIsSufficientReturnsAnswerAndTrustedCitation()
    {
        using var host = new ApiTestHost();
        using var createResponse = await PutDocumentAsync(
            host.Client,
            "cache-runbook",
            "cache-recovery.md",
            "# Recovery\nRestart the cache service.");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var queryResponse = await PostQuestionAsync(
            host.Client,
            "How do I recover the cache?");

        Assert.Equal(HttpStatusCode.OK, queryResponse.StatusCode);
        using var query = await ReadJsonAsync(queryResponse);
        var result = query.RootElement;
        Assert.Equal("answered", result.GetProperty("status").GetString());
        Assert.Equal("sufficient", result.GetProperty("evidenceAssessment").GetString());
        Assert.Equal("Restart the cache service.", result.GetProperty("answer").GetString());
        var citation = Assert.Single(result.GetProperty("citations").EnumerateArray());
        Assert.Equal("cache-runbook", citation.GetProperty("documentId").GetString());
        Assert.Equal(1, citation.GetProperty("documentVersion").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(citation.GetProperty("chunkId").GetString()));
        Assert.Equal("Recovery", citation.GetProperty("heading").GetString());
        Assert.Equal(2, citation.GetProperty("startLine").GetInt32());
        Assert.Equal(2, citation.GetProperty("endLine").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(result.GetProperty("traceId").GetString()));
        Assert.Equal(1, host.AnswerGenerator.GenerateCount);
    }

    [Fact]
    public async Task PostChatWhenEvidenceIsInsufficientReturnsAbstentionWithoutGeneration()
    {
        using var host = new ApiTestHost();

        using var queryResponse = await PostQuestionAsync(
            host.Client,
            "How do I recover an unknown service?");

        Assert.Equal(HttpStatusCode.OK, queryResponse.StatusCode);
        using var query = await ReadJsonAsync(queryResponse);
        var result = query.RootElement;
        Assert.Equal("insufficient_evidence", result.GetProperty("status").GetString());
        Assert.Equal("insufficient", result.GetProperty("evidenceAssessment").GetString());
        Assert.False(string.IsNullOrWhiteSpace(result.GetProperty("answer").GetString()));
        Assert.Empty(result.GetProperty("citations").EnumerateArray());
        Assert.False(string.IsNullOrWhiteSpace(result.GetProperty("traceId").GetString()));
        Assert.Equal(0, host.AnswerGenerator.GenerateCount);
    }

    [Fact]
    public async Task PostChatWhenQuestionIsBlankReturnsSafeValidationError()
    {
        using var host = new ApiTestHost();

        using var queryResponse = await PostQuestionAsync(host.Client, " ");

        Assert.Equal(HttpStatusCode.BadRequest, queryResponse.StatusCode);
        using var error = await ReadJsonAsync(queryResponse);
        Assert.Equal("INVALID_REQUEST", error.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.RootElement.GetProperty("traceId").GetString()));
        Assert.Equal(0, host.AnswerGenerator.GenerateCount);
    }

    [Fact]
    public async Task PostChatWhenQuestionExceedsConfiguredLimitReturnsSafeValidationError()
    {
        using var host = new ApiTestHost();

        using var queryResponse = await PostQuestionAsync(host.Client, new string('x', 101));

        Assert.Equal(HttpStatusCode.BadRequest, queryResponse.StatusCode);
        using var error = await ReadJsonAsync(queryResponse);
        Assert.Equal("INVALID_REQUEST", error.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.RootElement.GetProperty("traceId").GetString()));
        Assert.Equal(0, host.AnswerGenerator.GenerateCount);
    }

    [Fact]
    public async Task PostChatWhenProviderFailsReturnsSafeTechnicalErrorWithoutSensitiveDetail()
    {
        using var host = new ApiTestHost();
        using var createResponse = await PutDocumentAsync(
            host.Client,
            "cache-runbook",
            "cache-recovery.md",
            "Restart the cache service.");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var queryResponse = await PostQuestionAsync(
            host.Client,
            "trigger provider failure");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, queryResponse.StatusCode);
        var errorBody = await queryResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("sensitive provider detail", errorBody, StringComparison.Ordinal);
        Assert.DoesNotContain(
            host.LoggerProvider.Messages,
            message => message.Contains("sensitive provider detail", StringComparison.Ordinal));
        using var error = JsonDocument.Parse(errorBody);
        Assert.Equal("DEPENDENCY_UNAVAILABLE", error.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task PostChatWhenJsonIsMalformedReturnsSafeValidationError()
    {
        using var host = new ApiTestHost();
        using var content = new StringContent("{bad", Encoding.UTF8, "application/json");

        using var queryResponse = await host.Client.PostAsync("/api/chat", content);

        Assert.Equal(HttpStatusCode.BadRequest, queryResponse.StatusCode);
        using var error = await ReadJsonAsync(queryResponse);
        Assert.Equal("INVALID_REQUEST", error.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.RootElement.GetProperty("traceId").GetString()));
        Assert.Equal(0, host.AnswerGenerator.GenerateCount);
    }

    [Fact]
    public async Task OpenApiDocumentDescribesChatQueryRoute()
    {
        using var host = new ApiTestHost();

        using var response = await host.Client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadAsStringAsync();
        Assert.Contains("/api/chat", document, StringComparison.Ordinal);
        Assert.Contains("evidenceAssessment", document, StringComparison.Ordinal);
        Assert.Contains("insufficient_evidence", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LocalCollectionSupportsIngestionQueryReplacementAndDeletionSequence()
    {
        using var host = new ApiTestHost();

        using var createResponse = await PutDocumentAsync(
            host.Client,
            "cache-runbook",
            "cache-recovery.md",
            "# Recovery\nRestart the cache.");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var initialQuery = await PostQuestionAsync(host.Client, "How do I recover the cache?");
        using var initialResult = await ReadJsonAsync(initialQuery);
        Assert.Equal("answered", initialResult.RootElement.GetProperty("status").GetString());
        Assert.Equal(1, initialResult.RootElement
            .GetProperty("citations")
            .EnumerateArray()
            .Single()
            .GetProperty("documentVersion")
            .GetInt32());

        using var replaceResponse = await PutDocumentAsync(
            host.Client,
            "cache-runbook",
            "cache-recovery.md",
            "# Recovery\nRestart and verify the cache.");
        Assert.Equal(HttpStatusCode.OK, replaceResponse.StatusCode);

        using var replacementQuery = await PostQuestionAsync(host.Client, "How do I recover the cache?");
        using var replacementResult = await ReadJsonAsync(replacementQuery);
        Assert.Equal("answered", replacementResult.RootElement.GetProperty("status").GetString());
        Assert.Equal(2, replacementResult.RootElement
            .GetProperty("citations")
            .EnumerateArray()
            .Single()
            .GetProperty("documentVersion")
            .GetInt32());

        using var deleteResponse = await host.Client.DeleteAsync("/api/documents/cache-runbook");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using var deletedQuery = await PostQuestionAsync(host.Client, "How do I recover the cache?");
        using var deletedResult = await ReadJsonAsync(deletedQuery);
        Assert.Equal("insufficient_evidence", deletedResult.RootElement.GetProperty("status").GetString());
        Assert.Empty(deletedResult.RootElement.GetProperty("citations").EnumerateArray());
        Assert.Equal(2, host.AnswerGenerator.GenerateCount);
    }

    [Fact]
    public async Task PersistedCollectionRemainsAvailableAfterHostRestart()
    {
        using var host = new ApiTestHost();
        using var createResponse = await PutDocumentAsync(
            host.Client,
            "cache-runbook",
            "cache-recovery.md",
            "# Recovery\nRestart the cache.");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        host.Restart();

        using var queryResponse = await PostQuestionAsync(host.Client, "How do I recover the cache?");
        using var query = await ReadJsonAsync(queryResponse);
        Assert.Equal("answered", query.RootElement.GetProperty("status").GetString());
        Assert.Equal(1, query.RootElement
            .GetProperty("citations")
            .EnumerateArray()
            .Single()
            .GetProperty("documentVersion")
            .GetInt32());
    }

    [Fact]
    public async Task ChatRecordsSafeOperationalMetricsAndLogs()
    {
        using var metrics = new RagMetricsListener();
        metrics.Start();
        using var host = new ApiTestHost();
        const string sensitiveDocument = "SENSITIVE_DOCUMENT_MARKER";
        const string sensitiveQuestion = "SENSITIVE_QUESTION_MARKER";

        using var createResponse = await PutDocumentAsync(
            host.Client,
            "cache-runbook",
            "cache-recovery.md",
            $"# Recovery\n{sensitiveDocument}");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var answerResponse = await PostQuestionAsync(host.Client, sensitiveQuestion);
        Assert.Equal(HttpStatusCode.OK, answerResponse.StatusCode);

        using var deleteResponse = await host.Client.DeleteAsync("/api/documents/cache-runbook");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using var insufficientResponse = await PostQuestionAsync(host.Client, "unknown service");
        Assert.Equal(HttpStatusCode.OK, insufficientResponse.StatusCode);

        var logMessages = host.LoggerProvider.Messages;
        Assert.Contains(logMessages, message => message.Contains("RAG API request completed", StringComparison.Ordinal));
        Assert.Contains(logMessages, message => message.Contains("RAG chat completed", StringComparison.Ordinal));
        Assert.Contains(
            logMessages,
            message => message.Contains("Endpoint: /api/chat", StringComparison.Ordinal));
        Assert.DoesNotContain(logMessages, message => message.Contains(sensitiveDocument, StringComparison.Ordinal));
        Assert.DoesNotContain(logMessages, message => message.Contains(sensitiveQuestion, StringComparison.Ordinal));

        Assert.Contains(metrics.Measurements, measurement => measurement.Name == "rag.api.requests");
        Assert.Contains(metrics.Measurements, measurement => measurement.Name == "rag.api.request.duration");
        Assert.Contains(metrics.Measurements, measurement => measurement.Name == "rag.chat.outcomes");
        Assert.Contains(metrics.Measurements, measurement => measurement.Name == "rag.chat.answers_with_citations");
        Assert.Contains(metrics.Measurements, measurement => measurement.Name == "rag.chat.insufficient_evidence");
        Assert.Contains(
            metrics.Measurements,
            measurement => measurement.Name == "rag.api.requests"
                && measurement.Tags.Any(tag =>
                    tag.Key == "endpoint"
                    && string.Equals(tag.Value?.ToString(), "/api/chat", StringComparison.Ordinal)));
        Assert.DoesNotContain(
            metrics.Measurements.SelectMany(measurement => measurement.Tags),
            tag => tag.Value?.ToString()?.Contains(sensitiveDocument, StringComparison.Ordinal) == true
                || tag.Value?.ToString()?.Contains(sensitiveQuestion, StringComparison.Ordinal) == true);
    }

    [Fact]
    public void ChatTransportContractsDoNotExposeInfrastructureTypes()
    {
        var contractTypes = new[]
        {
            typeof(ChatQueryRequest),
            typeof(ChatQueryResponse),
            typeof(ChatCitationResponse)
        };

        foreach (var contractType in contractTypes)
        {
            Assert.DoesNotContain(
                contractType.GetProperties(),
                property => IsInfrastructureType(property.PropertyType));
        }
    }

    private static async Task<HttpResponseMessage> PutDocumentAsync(
        HttpClient client,
        string documentId,
        string fileName,
        string content)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        return await client.PutAsync($"/api/documents/{documentId}", form).ConfigureAwait(false);
    }

    private static async Task<HttpResponseMessage> PostQuestionAsync(
        HttpClient client,
        string question)
    {
        using var content = new StringContent(
            JsonSerializer.Serialize(new { question }),
            Encoding.UTF8,
            "application/json");
        return await client.PostAsync("/api/chat", content).ConfigureAwait(false);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        return JsonDocument.Parse(content);
    }

    private static bool IsInfrastructureType(Type type)
    {
        if (type.Assembly == typeof(RagDbContext).Assembly)
        {
            return true;
        }

        if (type.IsGenericType
            && type.GetGenericArguments().Any(IsInfrastructureType))
        {
            return true;
        }

        return type.FullName?.Contains("Ollama", StringComparison.Ordinal) == true
            || type.FullName?.Contains("Sqlite", StringComparison.Ordinal) == true;
    }

    private sealed class ApiTestHost : IDisposable
    {
        private readonly string _databasePath = Path.Combine(
            Path.GetTempPath(),
            $"rag-chat-api-{Guid.NewGuid():N}.db");
        private WebApplicationFactory<Program> _factory;

        public ApiTestHost()
        {
            AnswerGenerator = new TestRunbookAnswerGenerator();
            LoggerProvider = new CapturingLoggerProvider();
            _factory = CreateFactory();

            Client = _factory.CreateClient();
            using var scope = _factory.Services.CreateScope();
            var actualConnectionString = scope.ServiceProvider
                .GetRequiredService<RagDbContext>()
                .Database
                .GetConnectionString();
            Assert.Contains(_databasePath, actualConnectionString, StringComparison.Ordinal);
        }

        public HttpClient Client { get; private set; }

        public TestRunbookAnswerGenerator AnswerGenerator { get; }

        public CapturingLoggerProvider LoggerProvider { get; }

        public void Restart()
        {
            Client.Dispose();
            _factory.Dispose();
            _factory = CreateFactory();
            Client = _factory.CreateClient();
        }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }

        private WebApplicationFactory<Program> CreateFactory()
        {
            return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureLogging(logging =>
                    logging.ClearProviders().AddProvider(LoggerProvider));
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<RagDbContext>();
                    services.RemoveAll<DbContextOptions<RagDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<RagDbContext>>();
                    services.AddDbContext<RagDbContext>(options =>
                        options.UseSqlite($"Data Source={_databasePath};Foreign Keys=True;Pooling=False"));
                    services.RemoveAll<IOptions<RunbookDocumentOptions>>();
                    services.AddSingleton<IOptions<RunbookDocumentOptions>>(
                        Options.Create(new RunbookDocumentOptions { MaxDocumentSizeBytes = 128 }));
                    services.RemoveAll<IOptions<RunbookChatOptions>>();
                    services.AddSingleton<IOptions<RunbookChatOptions>>(
                        Options.Create(new RunbookChatOptions { MaxQuestionCharacters = 100 }));
                    services.RemoveAll<ITextEmbeddingGenerator>();
                    services.AddSingleton<ITextEmbeddingGenerator, TestTextEmbeddingGenerator>();
                    services.RemoveAll<IRunbookAnswerGenerator>();
                    services.AddSingleton<IRunbookAnswerGenerator>(AnswerGenerator);
                });
            });
        }
    }

    private sealed class TestTextEmbeddingGenerator : ITextEmbeddingGenerator
    {
        private static readonly float[] Embedding = [1f, 0f];

        public string ModelId => "offline-test-model";

        public Task<ReadOnlyMemory<float>> GenerateEmbeddingAsync(
            string text,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<ReadOnlyMemory<float>>(Embedding);
        }
    }

    private sealed class TestRunbookAnswerGenerator : IRunbookAnswerGenerator
    {
        public int GenerateCount { get; private set; }

        public Task<GeneratedRunbookAnswer> GenerateAsync(
            RunbookAnswerPrompt prompt,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (prompt.Question.Contains("trigger provider failure", StringComparison.Ordinal))
            {
                throw new HttpRequestException("sensitive provider detail");
            }

            GenerateCount++;
            var chunkId = prompt.Evidence[0].ChunkId;
            return Task.FromResult(new GeneratedRunbookAnswer(
                RunbookAnswerStatus.Answered,
                "Restart the cache service.",
                [chunkId]));
        }
    }

    private sealed class RagMetricsListener : IDisposable
    {
        private readonly ConcurrentQueue<MetricMeasurement> _measurements = new();
        private readonly MeterListener _listener = new();

        public IReadOnlyCollection<MetricMeasurement> Measurements => _measurements.ToArray();

        public void Start()
        {
            _listener.InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == "DevOpsAI.Rag.Api")
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            };
            _listener.SetMeasurementEventCallback<long>(
                (instrument, _, tags, _) => _measurements.Enqueue(
                    new MetricMeasurement(instrument.Name, CopyTags(tags))));
            _listener.SetMeasurementEventCallback<double>(
                (instrument, _, tags, _) => _measurements.Enqueue(
                    new MetricMeasurement(instrument.Name, CopyTags(tags))));
            _listener.Start();
        }

        private static KeyValuePair<string, object?>[] CopyTags(
            ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            var copy = new KeyValuePair<string, object?>[tags.Length];
            tags.CopyTo(copy);
            return copy;
        }

        public void Dispose()
        {
            _listener.Dispose();
        }
    }

    private sealed record MetricMeasurement(
        string Name,
        KeyValuePair<string, object?>[] Tags);

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _messages = new();

        public IReadOnlyCollection<string> Messages => _messages.ToArray();

        public ILogger CreateLogger(string categoryName)
        {
            return new CapturingLogger(_messages);
        }

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                messages.Enqueue(formatter(state, exception));
            }
        }
    }
}
