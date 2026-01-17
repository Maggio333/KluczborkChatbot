using System.Linq;

namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Wykrywa temat rozmowy na podstawie zapytania użytkownika (używa konfiguracji z JSON - DRY).
/// </summary>
public sealed class TopicDetector : ITopicDetector
{
    private readonly TopicMappingConfig _topicMapping;

    public TopicDetector(IConfigurationLoader configLoader)
    {
        _topicMapping = configLoader.LoadTopicMapping();
    }

    public string? DetectTopic(string userQuery)
    {
        if (string.IsNullOrWhiteSpace(userQuery))
        {
            return _topicMapping.DefaultTopic;
        }

        var queryLower = userQuery.ToLowerInvariant();
        var topicScores = new Dictionary<string, int>();

        // Liczymy dopasowania słów kluczowych dla każdego tematu
        foreach (var topic in _topicMapping.Topics)
        {
            var score = 0;
            foreach (var keyword in topic.Keywords)
            {
                if (queryLower.Contains(keyword.ToLowerInvariant()))
                {
                    score++;
                }
            }
            if (score > 0)
            {
                topicScores[topic.Id] = score;
            }
        }

        // Zwracamy temat z najwyższym wynikiem
        if (topicScores.Count > 0)
        {
            return topicScores.OrderByDescending(kvp => kvp.Value).First().Key;
        }

        return _topicMapping.DefaultTopic;
    }
}
