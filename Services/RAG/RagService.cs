namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Główny serwis RAG - orkiestruje wykrywanie mapy i budowanie promptów.
/// </summary>
public sealed class RagService : IRagService
{
    private readonly ITopicDetector _topicDetector;
    private readonly IMapDetector _mapDetector;
    private readonly IPromptBuilder _promptBuilder;

    public RagService(ITopicDetector topicDetector, IMapDetector mapDetector, IPromptBuilder promptBuilder)
    {
        _topicDetector = topicDetector;
        _mapDetector = mapDetector;
        _promptBuilder = promptBuilder;
    }

    public string? DetectTopic(string userQuery)
    {
        return _topicDetector.DetectTopic(userQuery);
    }

    public int? DetectMapNumber(string userQuery)
    {
        return _mapDetector.DetectMapNumber(userQuery);
    }

    public string BuildTopicDetectionPrompt(string userQuery)
    {
        return _promptBuilder.BuildTopicDetectionPrompt(userQuery);
    }

    public string BuildMapDetectionPrompt(string userQuery)
    {
        return _promptBuilder.BuildMapDetectionPrompt(userQuery);
    }

    public string BuildSystemPrompt(string userQuery, int? mapNumber, string? topicId = null)
    {
        return _promptBuilder.BuildSystemPrompt(userQuery, mapNumber, topicId);
    }
}
