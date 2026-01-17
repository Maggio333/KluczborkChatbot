using Microsoft.Extensions.DependencyInjection;
using BielikWpfChatDemo.Services;
using BielikWpfChatDemo.Services.RAG;

namespace BielikWpfChatDemo;

/// <summary>
/// Konfiguracja Dependency Injection.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Configuration Loader (SRP - tylko ładowanie konfiguracji)
        services.AddSingleton<Services.RAG.IConfigurationLoader, Services.RAG.ConfigurationLoader>();

        // RAG Services - zgodnie z SOLID
        services.AddSingleton<IDocumentLoader, DocumentLoader>();
        services.AddSingleton<Services.RAG.ITopicDetector, Services.RAG.TopicDetector>();
        services.AddSingleton<IMapDetector, MapDetector>();
        services.AddSingleton<IContextFinder, ContextFinder>();
        services.AddSingleton<IPromptBuilder, PromptBuilder>();
        services.AddSingleton<IRagService, Services.RAG.RagService>();

        // Chat Service
        services.AddSingleton<BielikChatService>();

        return services;
    }
}
