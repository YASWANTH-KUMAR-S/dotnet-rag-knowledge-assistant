using Microsoft.Extensions.DependencyInjection;
using RagAssistant.Application.Abstractions;
using RagAssistant.Application.Services;
using RagAssistant.Infrastructure.AI;
using RagAssistant.Infrastructure.Queue;
using RagAssistant.Infrastructure.VectorStore;

namespace RagAssistant.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddRagAssistantInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<ITextChunker, SlidingWindowTextChunker>();
        services.AddSingleton<IEmbeddingProvider, LocalHashedEmbeddingProvider>();
        services.AddSingleton<IAnswerSynthesizer, LocalGroundedSynthesizer>();
        services.AddSingleton<IVectorStore, InMemoryVectorStore>();
        services.AddSingleton<IIngestionQueue, ChannelIngestionQueue>();
        services.AddScoped<IRagService, RagService>();
        services.AddHostedService<IngestionBackgroundWorker>();
        return services;
    }
}
