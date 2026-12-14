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
        private readonly WebApplicationFactory<Program> _factory;

        public ApiTestHost()
        {
            AnswerGenerator = new TestRunbookAnswerGenerator();
            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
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

            Client = _factory.CreateClient();
            using var scope = _factory.Services.CreateScope();
            var actualConnectionString = scope.ServiceProvider
                .GetRequiredService<RagDbContext>()
                .Database
                .GetConnectionString();
            Assert.Contains(_databasePath, actualConnectionString, StringComparison.Ordinal);
        }

        public HttpClient Client { get; }

        public TestRunbookAnswerGenerator AnswerGenerator { get; }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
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
            GenerateCount++;
            var chunkId = prompt.Evidence[0].ChunkId;
            return Task.FromResult(new GeneratedRunbookAnswer(
                RunbookAnswerStatus.Answered,
                "Restart the cache service.",
                [chunkId]));
        }
    }
}
