namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Główny interfejs serwisu RAG - orkiestruje wykrywanie mapy i budowanie promptów.
/// </summary>
public interface IRagService
{
    /// <summary>
    /// Wykrywa temat rozmowy na podstawie zapytania.
    /// </summary>
    string? DetectTopic(string userQuery);

    /// <summary>
    /// Wykrywa numer mapy na podstawie zapytania.
    /// </summary>
    int? DetectMapNumber(string userQuery);

    /// <summary>
    /// Buduje prompt do wykrywania tematu (faza 0).
    /// </summary>
    string BuildTopicDetectionPrompt(string userQuery);

    /// <summary>
    /// Buduje prompt do wykrywania mapy (faza 1).
    /// </summary>
    string BuildMapDetectionPrompt(string userQuery);

    /// <summary>
    /// Buduje system prompt z kontekstem RAG (faza 2).
    /// </summary>
    string BuildSystemPrompt(string userQuery, int? mapNumber, string? topicId = null);
}
