using DevOpsAI.Rag.Api.ErrorHandling;
using DevOpsAI.Rag.Api.Observability;
using DevOpsAI.Rag.Application.Chat;
using DevOpsAI.Rag.Application.Documents;

namespace DevOpsAI.Rag.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddRagApiObservability(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<RagApiObservability>();

        return services;
    }

    public static IServiceCollection AddRagDocumentApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddProblemDetails();
        services.AddExceptionHandler<RagApiExceptionHandler>();
        services.AddScoped<ReplaceRunbookDocument>();
        services.AddScoped<DeleteRunbookDocument>();
        services.AddScoped<ListRunbookDocuments>();

        return services;
    }

    public static IServiceCollection AddRagChatApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<GenerateRunbookAnswer>();
        services.AddScoped<AskRunbookQuestion>();

        return services;
    }
}
